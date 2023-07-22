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
        private HttpClient HttpClient { get; set; }
        private OzonContext OzonContext { get; set; }
        private LogWriter LogWriter { get; set; }
        public DailyDeliveryCommand (HttpClient httpClient, OzonContext ozonContext, LogWriter logWriter) { 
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
                analytics_data = true
            };
            requestModel.limit = 1000;


            List<DailyDeliveryItemModel> items = new ();

            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                JsonContent jsonContent = JsonContent.Create(requestModel);
                var request = new DeliveryRequest<DailyDeliveryModel, DailyDeliveryItemModel> (HttpClient, jsonContent , OzonContext, LogWriter);
                await RequestHelper.TryRunRequest(request);
                var res = request.Result;
                if (res == null || res.result.Count == 0)
                {
                    break;
                }

                items.AddRange(res.result);
                requestModel.offset += 1000;
            }

            foreach (var item in items) { 
                item.update_time = DateTime.UtcNow;
            }

            await OzonContext.OzonDailyDeliveryItems.AddRangeAsync(items);
            await OzonContext.SaveChangesAsync();
        }
    }
}
