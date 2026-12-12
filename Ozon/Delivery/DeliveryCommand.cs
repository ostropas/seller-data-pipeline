using MarketplaceAnalytics.ApiClients;
using MarketplaceAnalytics.ApiClients.Ozon;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.Ozon.Delivery
{
    internal class DeliveryCommand : OzonBaseCommand, ICommand
    {
        private readonly RunStart _runStart;

        public DeliveryCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<DeliveryCommand> logger, IAdditionalInfo additionalInfo,
            RunStart runStart) : base(ozonApiClient, ozonContext, logger, additionalInfo)
        {
            _runStart = runStart;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<DeliveryItemModel> items = await OffsetPaging.ReadAll(
                offset => _apiClient.GetDeliveryItems<DeliveryItemModel>(offset, _runStart.Utc, 60, cancellationToken),
                OzonApiClient.PageSize, "Ozon v2/posting/fbo/list", cancellationToken);

            if (items.Count == 0)
            {
                return;
            }

            _additionalInfo.AddAdditionalInfo(items);
            items = _ozonContext.LastPerKey(items, item => item.posting_number);

            List<string> postingNumbers = items.Select(item => item.posting_number).ToList();
            List<DeliveryItemModel> stored = await StoredDeliveries(_ozonContext, items[0].store_id, postingNumbers).ToListAsync(cancellationToken);
            List<DeliveryItemModel> newItems = MergeIntoStored(items, stored);

            if (newItems.Count > 0)
            {
                await _ozonContext.OzonDeliveryItems.AddRangeAsync(newItems, cancellationToken);
            }
            await _ozonContext.SaveChangesAsync(cancellationToken);
        }

        // Without the includes financial_data stays null on loaded rows, and their payouts never get updated.
        // Postings stored before store_id existed have an empty one: they are matched too and get the store,
        // unless the store already has its own row for the posting.
        internal static IQueryable<DeliveryItemModel> StoredDeliveries(OzonContext context, string store, IReadOnlyCollection<string> postingNumbers) =>
            context.OzonDeliveryItems
                .Include(delivery => delivery.financial_data)
                .ThenInclude(financialData => financialData.products)
                .Where(delivery => (delivery.store_id == store || delivery.store_id == "") && postingNumbers.Contains(delivery.posting_number));

        // Matched by posting, not by order: one Ozon order can be split into several postings.
        internal static List<DeliveryItemModel> MergeIntoStored(IEnumerable<DeliveryItemModel> fromApi, IEnumerable<DeliveryItemModel> stored)
        {
            ILookup<string, DeliveryItemModel> storedByPosting = stored.ToLookup(delivery => delivery.posting_number);
            List<DeliveryItemModel> newItems = [];
            foreach (DeliveryItemModel item in fromApi)
            {
                DeliveryItemModel? storedItem = storedByPosting[item.posting_number].OrderBy(delivery => delivery.store_id == "").FirstOrDefault();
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
            stored.store_id = fromApi.store_id;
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
