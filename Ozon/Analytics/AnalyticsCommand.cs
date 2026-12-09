using MarketplaceAnalytics.ApiClients.Ozon;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Reflection;

namespace MarketplaceAnalytics.Ozon.Analytics
{
    internal class AnalyticsCommand : OzonBaseCommand, ICommand
    {
        public AnalyticsCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<AnalyticsCommand> logger, IAdditionalInfo additionalInfo) :
            base(ozonApiClient, ozonContext, logger, additionalInfo)
        {
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            AnalyticsRequestModel requestModel = new AnalyticsRequestModel ();
            requestModel.offset = 0;
            requestModel.limit = 1000;

            DateTime dateTime = DateTime.UtcNow.Date;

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

            string currentDate = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");
            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var res = await _apiClient.GetAnalytics(requestModel);
                if (res.Count == 0)
                {
                    break;
                }

                foreach (var item in res)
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
                            float metricValue = item.metrics[i];
                            PropertyInfo prop = type.GetProperty(metricName)
                                ?? throw new InvalidOperationException($"{nameof(AnalyticsModel)} has no property for metric '{metricName}'");
                            prop.SetValue(newModel, metricValue, null);
                        } else
                        {
                            throw new InvalidOperationException(
                                $"Ozon analytics returned {item.metrics.Count} metrics for {requestModel.metrics.Count} requested");
                        }
                    }

                    results.Add(newModel);
                }

                requestModel.offset += 1000;
            }

            requestModel.offset = 0;
            requestModel.metrics = metrics.Skip(12).ToList();


            maxCount = 100;
            while (true && maxCount-- > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var res = await _apiClient.GetAnalytics(requestModel);
                if (res.Count == 0)
                {
                    break;
                }

                foreach (var item in res)
                {
                    string id = item.dimensions[0].id;
                    AnalyticsModel? newModel = results.FirstOrDefault(x => x.ozon_id == id);

                    if (newModel == null)
                    {
                        continue;
                    }

                    Type type = newModel.GetType();
                    for (int i = 0; i < requestModel.metrics.Count; i++)
                    {
                        if (i < requestModel.metrics.Count && i < item.metrics.Count)
                        {
                            string metricName = requestModel.metrics[i];
                            float metricValue = item.metrics[i];
                            PropertyInfo prop = type.GetProperty(metricName)
                                ?? throw new InvalidOperationException($"{nameof(AnalyticsModel)} has no property for metric '{metricName}'");
                            prop.SetValue(newModel, metricValue, null);
                        } else
                        {
                            throw new InvalidOperationException(
                                $"Ozon analytics returned {item.metrics.Count} metrics for {requestModel.metrics.Count} requested");
                        }
                    }


                }

                requestModel.offset += 1000;
            }

            _additionalInfo.AddAdditionalInfo(results);

            await _ozonContext.OzonAnalytics.AddRangeAsync(results, cancellationToken);
            await _ozonContext.SaveChangesAsync(cancellationToken);
        }

        public string GetGroup() => "OzonAnalytics";
    }
}
