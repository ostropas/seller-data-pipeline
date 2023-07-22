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
        private HttpClient HttpClient { get; set; }
        private OzonContext OzonContext { get; set; }
        private LogWriter LogWriter { get; set; }
        public DeliveryCommand (HttpClient httpClient, OzonContext ozonContext, LogWriter logWriter) { 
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

            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                JsonContent jsonContent = JsonContent.Create(requestModel);
                var request = new DeliveryRequest<DeliveryModel, DeliveryItemModel> (HttpClient, jsonContent , OzonContext, LogWriter);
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

            OzonContext.OzonDeliveryItems.RemoveRange(OzonContext.OzonDeliveryItems);
            await OzonContext.OzonDeliveryItems.AddRangeAsync(items);
            await OzonContext.SaveChangesAsync();
        }
    }
}
