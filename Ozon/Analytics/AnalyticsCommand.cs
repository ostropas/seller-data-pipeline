using MarketplaceAnalytics.ApiClients;
using MarketplaceAnalytics.ApiClients.Ozon;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net.Http.Json;
using System.Reflection;

namespace MarketplaceAnalytics.Ozon.Analytics
{
    internal sealed class AnalyticsCommand : OzonBaseCommand, ICommand
    {
        private readonly TimeProvider _timeProvider;

        public AnalyticsCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<AnalyticsCommand> logger, IAdditionalInfo additionalInfo,
            TimeProvider timeProvider) :
            base(ozonApiClient, ozonContext, logger, additionalInfo)
        {
            _timeProvider = timeProvider;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<AnalyticsModel> results = await LoadAnalytics(_apiClient, _timeProvider.GetUtcNow().UtcDateTime.Date, cancellationToken);

            _additionalInfo.AddAdditionalInfo(results);

            await _ozonContext.UpsertAsync(results, row => new { row.store_id, row.ozon_id, row.ozon_date }, cancellationToken);
        }

        internal static async Task<List<AnalyticsModel>> LoadAnalytics(OzonApiClient apiClient, DateTime today, CancellationToken cancellationToken)
        {
            AnalyticsRequestModel requestModel = new AnalyticsRequestModel ();
            requestModel.offset = 0;
            requestModel.limit = OzonApiClient.PageSize;

            DateTime dateTime = today;

            requestModel.date_to = string.Format("{0:yyyy-MM-dd}", dateTime);
            dateTime = dateTime.AddDays(-1);
            requestModel.date_from = string.Format("{0:yyyy-MM-dd}", dateTime);

            List<string> metrics = new List<string>()
            {
                "hits_view_search",
                "hits_view_pdp",
                "hits_view",
                "hits_tocart_search",
                "hits_tocart_pdp",
                "hits_tocart",
                "session_view_search",
                "session_view_pdp",
                "session_view",
                "conv_tocart_search",
                "conv_tocart_pdp",
                "conv_tocart",
                "revenue",
                "returns",
                "cancellations",
                "ordered_units",
                "position_category"
            };

            requestModel.metrics = metrics.Take(12).ToList();

            List<AnalyticsModel> results = new List<AnalyticsModel>();
            Dictionary<(string Sku, string Day), AnalyticsModel> rowsBySkuAndDay = new();

            string currentDate = today.ToString("yyyy-MM-dd");
            foreach (AnalyticsResponseItemDataModel item in await ReadAnalyticsPages(apiClient, requestModel, cancellationToken))
            {
                string itemDate = item.dimensions[1].id;
                if (currentDate.Equals(itemDate)) continue;
                
                AnalyticsModel newModel = new AnalyticsModel();
                newModel.ozon_id = item.dimensions[0].id;
                newModel.ozon_name = item.dimensions[0].name;
                newModel.ozon_date = itemDate;

                Type type = newModel.GetType();
                for (int i = 0; i < requestModel.metrics.Count; i++)
                {
                    if (i < requestModel.metrics.Count && i < item.metrics.Count)
                    {
                        string metricName = requestModel.metrics[i];
                        decimal metricValue = item.metrics[i];
                        PropertyInfo prop = type.GetProperty(metricName)
                            ?? throw new InvalidOperationException($"{nameof(AnalyticsModel)} has no property for metric '{metricName}'");
                        prop.SetValue(newModel, Convert.ChangeType(metricValue, prop.PropertyType, CultureInfo.InvariantCulture), null);
                    } else
                    {
                        throw new InvalidOperationException(
                            $"Ozon analytics returned {item.metrics.Count} metrics for {requestModel.metrics.Count} requested");
                    }
                }

                if (!rowsBySkuAndDay.TryAdd((newModel.ozon_id, newModel.ozon_date), newModel))
                {
                    throw new InvalidOperationException(
                        $"Ozon analytics returned sku {newModel.ozon_id} for {newModel.ozon_date} more than once");
                }

                results.Add(newModel);
            }

            requestModel.metrics = metrics.Skip(12).ToList();

            foreach (AnalyticsResponseItemDataModel item in await ReadAnalyticsPages(apiClient, requestModel, cancellationToken))
            {
                // Ozon also returns today's partial day; only rows from the first pass may be filled.
                if (!rowsBySkuAndDay.TryGetValue((item.dimensions[0].id, item.dimensions[1].id), out AnalyticsModel? newModel))
                {
                    continue;
                }

                Type type = newModel.GetType();
                for (int i = 0; i < requestModel.metrics.Count; i++)
                {
                    if (i < requestModel.metrics.Count && i < item.metrics.Count)
                    {
                        string metricName = requestModel.metrics[i];
                        decimal metricValue = item.metrics[i];
                        PropertyInfo prop = type.GetProperty(metricName)
                            ?? throw new InvalidOperationException($"{nameof(AnalyticsModel)} has no property for metric '{metricName}'");
                        prop.SetValue(newModel, Convert.ChangeType(metricValue, prop.PropertyType, CultureInfo.InvariantCulture), null);
                    } else
                    {
                        throw new InvalidOperationException(
                            $"Ozon analytics returned {item.metrics.Count} metrics for {requestModel.metrics.Count} requested");
                    }
                }
            }

            return results;
        }

        private static Task<List<AnalyticsResponseItemDataModel>> ReadAnalyticsPages(
            OzonApiClient apiClient, AnalyticsRequestModel requestModel, CancellationToken cancellationToken) =>
            OffsetPaging.ReadAll(
                offset =>
                {
                    requestModel.offset = offset;
                    return apiClient.GetAnalytics(requestModel, cancellationToken);
                },
                OzonApiClient.PageSize, "Ozon v1/analytics/data", cancellationToken);

        public string GetGroup() => "OzonAnalytics";
    }
}
