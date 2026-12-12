using MarketplaceAnalytics.ApiClients;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.Ozon.Analytics;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace MarketplaceAnalytics.Ozon.Delivery
{
    internal class DailyDeliveryCommand : OzonBaseCommand, ICommand
    {
        private readonly RunStart _runStart;

        public DailyDeliveryCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<DailyDeliveryCommand> logger, IAdditionalInfo additionalInfo,
            RunStart runStart) : base(ozonApiClient, ozonContext, logger, additionalInfo)
        {
            _runStart = runStart;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<DailyDeliveryItemModel> items = await OffsetPaging.ReadAll(
                offset => _apiClient.GetDeliveryItems<DailyDeliveryItemModel>(offset, _runStart.Utc, 1, cancellationToken),
                OzonApiClient.PageSize, "Ozon v2/posting/fbo/list", cancellationToken);

            if (items.Count == 0)
            {
                return;
            }

            _additionalInfo.AddAdditionalInfo(items);
            items = _ozonContext.LastPerKey(items, item => item.posting_number);
            string store = items[0].store_id;
            DateOnly day = items[0].snapshot_date;
            List<string> postingNumbers = items.Select(item => item.posting_number).ToList();
            await _ozonContext.ReplaceAsync(
                _ozonContext.OzonDailyDeliveryItems.Where(item =>
                    item.store_id == store && item.snapshot_date == day && postingNumbers.Contains(item.posting_number)),
                items, cancellationToken);
        }

        public string GetGroup() => "OzonDailyDelivery";
    }
}
