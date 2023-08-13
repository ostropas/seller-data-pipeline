using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Delivery
{
    internal class DailyDeliveryCommand : ICommand
    {
        private Func<HttpClient> HttpClient { get; set; }
        private OzonContext OzonContext { get; set; }
        private LogWriter LogWriter { get; set; }
        public DailyDeliveryCommand (Func<HttpClient> httpClient, OzonContext ozonContext, LogWriter logWriter) { 
            HttpClient = httpClient;
            OzonContext = ozonContext;
            LogWriter = logWriter;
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

            DeliveryRequest<DailyDeliveryModel, DailyDeliveryItemModel> request = new DeliveryRequest<DailyDeliveryModel, DailyDeliveryItemModel>(HttpClient, null, OzonContext, LogWriter);
            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                JsonContent jsonContent = JsonContent.Create(requestModel);
                request.UpdateHttpContent(jsonContent);
                await RequestHelper.TryRunRequest(request);
                var res = request.Result;
                if (res == null || res.result.Count == 0)
                {
                    break;
                }

                items.AddRange(res.result);
                requestModel.offset += 1000;
            }
            request.Dispose();

            foreach (var item in items) { 
                item.update_time = DateTime.UtcNow;
            }

            OzonContext.ExecuteOperation(() =>
            {
                OzonContext.OzonDailyDeliveryItems.AddRangeAsync(items);
                OzonContext.SaveChanges();
            });
        }

        public void Dispose()
        {
        }
    }
}
