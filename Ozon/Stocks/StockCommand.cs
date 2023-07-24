using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Stocks
{
    internal class StockCommand : ICommand
    {
        private Func<HttpClient> HttpClient { get; set; }
        private OzonContext OzonContext { get; set; }
        private LogWriter LogWriter { get; set; }
        public StockCommand(Func<HttpClient> httpClient, OzonContext ozonContext, LogWriter logWriter) { 
            HttpClient = httpClient;
            OzonContext = ozonContext;
            LogWriter = logWriter;
        }

        public async Task Execute()
        {
            StockRequestModel requestModel = new StockRequestModel();
            requestModel.offset = 0;


            List<StockItemModel> items = new List<StockItemModel>();

            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                JsonContent stockReportContent = JsonContent.Create(requestModel);
                StockRequest stockRequest = new StockRequest(HttpClient, stockReportContent, OzonContext, LogWriter);
                await RequestHelper.TryRunRequest(stockRequest);
                var res = stockRequest.Result;
                if (res.result.rows.Count == 0)
                {
                    break;
                }

                items.AddRange(res.result.rows);
                requestModel.offset += 1000;
                stockRequest.Dispose();
            }

            foreach (var item in items) { 
                item.update_time = DateTime.UtcNow;
            }

            OzonContext.ExecuteOperation(() =>
            {
                OzonContext.OzonStocks.AddRange(items);
                OzonContext.SaveChanges();
            });
        }

        public void Dispose()
        {
        }
    }
}
