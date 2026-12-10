using MarketplaceAnalytics.ApiClients;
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
            List<DailyDeliveryItemModel> items = await OffsetPaging.ReadAll(
                offset => _apiClient.GetDeliveryItems<DailyDeliveryItemModel>(offset, 1, cancellationToken),
                OzonApiClient.PageSize, "Ozon v2/posting/fbo/list", cancellationToken);

            _additionalInfo.AddAdditionalInfo(items);

            await _ozonContext.OzonDailyDeliveryItems.AddRangeAsync(items, cancellationToken);
            await _ozonContext.SaveChangesAsync(cancellationToken);
        }

        public string GetGroup() => "OzonDailyDelivery";
    }
}
