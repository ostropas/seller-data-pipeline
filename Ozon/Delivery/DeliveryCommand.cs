using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Delivery
{
    internal class DeliveryCommand : ICommand
    {
        private Func<HttpClient> HttpClient { get; set; }
        private OzonContext OzonContext { get; set; }
        private LogWriter LogWriter { get; set; }
        public DeliveryCommand (Func<HttpClient> httpClient, OzonContext ozonContext, LogWriter logWriter) { 
            HttpClient = httpClient;
            OzonContext = ozonContext;
            LogWriter = logWriter;
        }

        public async Task Execute()
        {
            DeliveryRequestModel requestModel = new DeliveryRequestModel();
            requestModel.offset = 0;
            DateTime dateTime = DateTime.UtcNow.Date;
            dateTime = dateTime.AddDays(-14);

            requestModel.filter = new Filter()
            {
                since = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", dateTime)
            };
            requestModel.with = new With()
            {
                analytics_data = true
            };
            requestModel.limit = 1000;


            List<DeliveryItemModel> items = new ();

            var request = new DeliveryRequest<DeliveryModel, DeliveryItemModel> (HttpClient, null , OzonContext, LogWriter);
            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                JsonContent jsonContent = JsonContent.Create(requestModel);
                request.UpdateHttpContent (jsonContent);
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
                OzonContext.OzonDeliveryItems.RemoveRange(OzonContext.OzonDeliveryItems);
                OzonContext.OzonDeliveryItems.AddRange(items);
                OzonContext.SaveChanges();
            });
        }

        public void Dispose()
        {
        }
    }
}
