using MarketplaceAnalytics.ApiClients.Ozon;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.Ozon.Delivery
{
    public class DeliveryCommand : OzonBaseCommand, ICommand
    {
        public DeliveryCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<DeliveryCommand> logger) : base(ozonApiClient, ozonContext, logger)
        {
        }

        public async Task Execute()
        {
            DeliveryRequestModel requestModel = new DeliveryRequestModel();
            requestModel.offset = 0;
            DateTime dateTime = DateTime.UtcNow.Date;
            dateTime = dateTime.AddDays(-14);

            requestModel.filter = new Filter()
            {
                since = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", dateTime)
            };
            requestModel.with = new With()
            {
                analytics_data = true,
                financial_data = true
            };
            requestModel.limit = 1000;


            List<DeliveryItemModel> items = new ();

            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                List<DeliveryItemModel>? res = await _apiClient.GetDeliveryItems<DeliveryItemModel>(requestModel);
                if (res.Count == 0)
                {
                    break;
                }

                items.AddRange(res);
                requestModel.offset += 1000;
            }

            foreach (var item in items) { 
                item.update_time = DateTime.UtcNow;
            }

            List<DeliveryItemModel> newItems = new List<DeliveryItemModel> ();
            foreach (DeliveryItemModel item in items) {
                DeliveryItemModel foundItem = _ozonContext.OzonDeliveryItems.FirstOrDefault(x => x.order_id == item.order_id);
                if (foundItem != null)
                {
                    foundItem.update_time = item.update_time;
                    foundItem.status = item.status;
                    if (foundItem.financial_data == null || item.financial_data == null) continue;
                    foreach (FinancialProduct financialProduct in foundItem.financial_data.products) {
                        FinancialProduct financialProductFromResponse = item.financial_data.products.FirstOrDefault(x => x.product_id == financialProduct.product_id);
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
                await _ozonContext.OzonDeliveryItems.AddRangeAsync(newItems);
            }
            await _ozonContext.SaveChangesAsync();
        }

        public string GetGroup()
        {
            return "OzonDelivery";
        }
    }
}
