using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Analytics
{
    internal class AnalyticsCommand : ICommand
    {
        private Func<HttpClient> HttpClient { get; set; }
        private OzonContext OzonContext { get; set; }
        private LogWriter LogWriter { get; set; }
        public AnalyticsCommand  (Func<HttpClient> httpClient, OzonContext ozonContext, LogWriter logWriter) { 
            HttpClient = httpClient;
            OzonContext = ozonContext;
            LogWriter = logWriter;
        }

        public async Task Execute()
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
                "delivered_units",
                "adv_view_pdp",
                "adv_view_search_category",
                "adv_view_all",
                "adv_sum_all",
                "position_category",
                "postings",
                "postings_premium"
            };

            requestModel.metrics = metrics.Take(14).ToList();

            List<AnalyticsModel> results = new List<AnalyticsModel>();

            AnalyticsRequest request = new AnalyticsRequest(HttpClient, null , OzonContext, LogWriter);
            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                JsonContent jsonContent = JsonContent.Create(requestModel);
                request.UpdateHttpContent(jsonContent);
                await RequestHelper.TryRunRequest(request);
                var res = request.Result;
                if (res == null || res.result == null || res.result.data.Count == 0)
                {
                    break;
                }

                foreach (var item in res.result.data)
                {
                    AnalyticsModel newModel = new AnalyticsModel();
                    newModel.ozon_id = item.dimensions[0].id;
                    newModel.ozon_name = item.dimensions[0].name;
                    newModel.ozon_date = item.dimensions[1].id;
                    newModel.update_time = DateTime.UtcNow;

                    Type type = newModel.GetType();
                    for (int i = 0; i < requestModel.metrics.Count; i++)
                    {
                        if (i < requestModel.metrics.Count && i < item.metrics.Count)
                        {
                            string metricName = requestModel.metrics[i];
                            float metricValue = item.metrics[i];
                            PropertyInfo prop = type.GetProperty(metricName);
                            prop.SetValue(newModel, metricValue, null);
                        } else
                        {
                            Console.WriteLine("Incorrect analytics data: invalid metric index");
                            return;
                        }
                    }

                    results.Add(newModel);
                }

                requestModel.offset += 1000;
            }

            requestModel.offset = 0;
            requestModel.metrics = metrics.Skip(14).ToList();


            maxCount = 100;
            while (true && maxCount-- > 0)
            {
                JsonContent jsonContent = JsonContent.Create(requestModel);
                request.UpdateHttpContent(jsonContent);
                await RequestHelper.TryRunRequest(request);
                var res = request.Result;
                if (res == null || res.result == null || res.result.data.Count == 0)
                {
                    break;
                }

                foreach (var item in res.result.data)
                {
                    string id = item.dimensions[0].id;
                    AnalyticsModel newModel = results.FirstOrDefault(x => x.ozon_id == id);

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
                            PropertyInfo prop = type.GetProperty(metricName);
                            prop.SetValue(newModel, metricValue, null);
                        } else
                        {
                            Console.WriteLine("Incorrect analytics data: invalid metric index");
                            return;
                        }
                    }


                }

                requestModel.offset += 1000;
            }

            request.Dispose();

            OzonContext.ExecuteOperation(() =>
            {
                OzonContext.OzonAnalytics.AddRangeAsync(results);
                OzonContext.SaveChanges();
            });
        }

        public void Dispose()
        {
        }
    }
}
