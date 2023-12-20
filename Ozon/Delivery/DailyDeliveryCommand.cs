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
            int offset = 0;
            List<DailyDeliveryItemModel> items = new ();

            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                var res = await _apiClient.GetDeliveryItems<DailyDeliveryItemModel>(offset, 1);
                if (res.Count == 0)
                {
                    break;
                }

                items.AddRange(res);
                offset += 1000;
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
