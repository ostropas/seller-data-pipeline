using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.Ozon.Analytics;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace MarketplaceAnalytics.Ozon.Delivery
{
    internal class DailyDeliveryCommand : OzonBaseCommand, ICommand
    {
        public DailyDeliveryCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<DailyDeliveryCommand> logger, IAdditionalInfo additionalInfo) :
            base(ozonApiClient, ozonContext, logger, additionalInfo)
        {
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            int offset = 0;
            List<DailyDeliveryItemModel> items = new ();

            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var res = await _apiClient.GetDeliveryItems<DailyDeliveryItemModel>(offset, 1, cancellationToken);
                if (res.Count == 0)
                {
                    break;
                }

                items.AddRange(res);
                offset += 1000;
            }

            _additionalInfo.AddAdditionalInfo(items);

            await _ozonContext.OzonDailyDeliveryItems.AddRangeAsync(items, cancellationToken);
            await _ozonContext.SaveChangesAsync(cancellationToken);
        }

        public string GetGroup() => "OzonDailyDelivery";
    }
}
