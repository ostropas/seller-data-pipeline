using MarketplaceAnalytics.ApiClients.Ozon;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace MarketplaceAnalytics.Ozon.Delivery
{
    internal class DailyDeliveryCommand : OzonBaseCommand, ICommand
    {
        public DailyDeliveryCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<DailyDeliveryCommand> logger) : base(ozonApiClient, ozonContext, logger)
        {
        }

        public async Task Execute()
        {
            DeliveryRequestModel requestModel = new DeliveryRequestModel();
            requestModel.offset = 0;
            DateTime dateTime = DateTime.UtcNow.Date;

            requestModel.filter = new Filter()
            {
                to = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", dateTime)
            };

            dateTime = dateTime.AddDays(-1);
            requestModel.filter.since = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", dateTime);

            requestModel.with = new With()
            {
                analytics_data = true,
                financial_data = true
            };
            requestModel.limit = 1000;


            List<DailyDeliveryItemModel> items = new ();

            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                var res = await _apiClient.GetDeliveryItems<DailyDeliveryItemModel>(requestModel);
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

            await _ozonContext.OzonDailyDeliveryItems.AddRangeAsync(items);
            await _ozonContext.SaveChangesAsync();
        }

        public string GetGroup()
        {
            return "OzonDelivery";
        }
    }
}
