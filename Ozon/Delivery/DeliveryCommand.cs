using MarketplaceAnalytics.ApiClients.Ozon;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.Ozon.Delivery
{
    public class DeliveryCommand : OzonBaseCommand, ICommand
    {
        public DeliveryCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<DeliveryCommand> logger, IAdditionalInfo additionalInfo) : base(ozonApiClient, ozonContext, logger, additionalInfo)
        {
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            int offset = 0;


            List<DeliveryItemModel> items = new ();

            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                List<DeliveryItemModel> res = await _apiClient.GetDeliveryItems<DeliveryItemModel>(offset, 60, cancellationToken);
                if (res.Count == 0)
                {
                    break;
                }

                items.AddRange(res);
                offset += 1000;
            }

            _additionalInfo.AddAdditionalInfo(items);

            List<string> postingNumbers = items.Select(item => item.posting_number).Distinct().ToList();
            List<DeliveryItemModel> stored = await StoredDeliveries(_ozonContext, postingNumbers).ToListAsync(cancellationToken);
            List<DeliveryItemModel> newItems = MergeIntoStored(items, stored);

            if (newItems.Count > 0)
            {
                await _ozonContext.OzonDeliveryItems.AddRangeAsync(newItems, cancellationToken);
            }
            await _ozonContext.SaveChangesAsync(cancellationToken);
        }

        // Without the includes financial_data stays null on loaded rows, and their payouts never get updated.
        internal static IQueryable<DeliveryItemModel> StoredDeliveries(OzonContext context, IReadOnlyCollection<string> postingNumbers) =>
            context.OzonDeliveryItems
                .Include(delivery => delivery.financial_data)
                .ThenInclude(financialData => financialData.products)
                .Where(delivery => postingNumbers.Contains(delivery.posting_number));

        // Matched by posting, not by order: one Ozon order can be split into several postings.
        internal static List<DeliveryItemModel> MergeIntoStored(IEnumerable<DeliveryItemModel> fromApi, IEnumerable<DeliveryItemModel> stored)
        {
            ILookup<string, DeliveryItemModel> storedByPosting = stored.ToLookup(delivery => delivery.posting_number);
            List<DeliveryItemModel> newItems = [];
            foreach (DeliveryItemModel item in fromApi)
            {
                DeliveryItemModel? storedItem = storedByPosting[item.posting_number].FirstOrDefault();
                if (storedItem != null)
                {
                    ApplyUpdate(storedItem, item);
                }
                else
                {
                    newItems.Add(item);
                }
            }

            return newItems;
        }

        internal static void ApplyUpdate(DeliveryItemModel stored, DeliveryItemModel fromApi)
        {
            stored.update_time = fromApi.update_time;
            stored.status = fromApi.status;
            if (stored.financial_data == null || fromApi.financial_data == null)
            {
                return;
            }

            foreach (FinancialProduct product in stored.financial_data.products)
            {
                FinancialProduct? productFromApi = fromApi.financial_data.products.FirstOrDefault(x => x.product_id == product.product_id);
                if (productFromApi == null)
                {
                    continue;
                }

                product.commission_amount = productFromApi.commission_amount;
                product.commission_percent = productFromApi.commission_percent;
                product.payout = productFromApi.payout;
            }
        }

        public string GetGroup() => "OzonDelivery";
    }
}
