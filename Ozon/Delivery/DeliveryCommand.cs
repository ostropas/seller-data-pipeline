using MarketplaceAnalytics.ApiClients.Ozon;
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
                List<DeliveryItemModel>? res = await _apiClient.GetDeliveryItems<DeliveryItemModel>(offset, 60);
                if (res.Count == 0)
                {
                    break;
                }

                items.AddRange(res);
                offset += 1000;
            }

            _additionalInfo.AddAdditionalInfo(items);

            List<DeliveryItemModel> newItems = new List<DeliveryItemModel> ();
            foreach (DeliveryItemModel item in items) {
                DeliveryItemModel? foundItem = _ozonContext.OzonDeliveryItems.FirstOrDefault(x => x.order_id == item.order_id);
                if (foundItem != null)
                {
                    foundItem.update_time = item.update_time;
                    foundItem.status = item.status;
                    if (foundItem.financial_data == null || item.financial_data == null) continue;
                    foreach (FinancialProduct financialProduct in foundItem.financial_data.products) {
                        FinancialProduct? financialProductFromResponse = item.financial_data.products.FirstOrDefault(x => x.product_id == financialProduct.product_id);
                        if (financialProductFromResponse == null) continue;

                        financialProduct.commission_amount = financialProductFromResponse.commission_amount;
                        financialProduct.commission_percent = financialProductFromResponse.commission_percent;
                        financialProduct.payout = financialProductFromResponse.payout;
                    }
                } 
                else
                {
                    newItems.Add(item);
                }
            }
            if (newItems.Count > 0)
            {
                await _ozonContext.OzonDeliveryItems.AddRangeAsync(newItems, cancellationToken);
            }
            await _ozonContext.SaveChangesAsync(cancellationToken);
        }

        public string GetGroup() => "OzonDelivery";
    }
}
