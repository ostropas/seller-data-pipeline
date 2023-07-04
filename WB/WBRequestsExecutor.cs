using MarketplaceAnalytics.WB.Stocks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB
{
    internal class WBRequestsExecutor : IBaseExecutor
    {
        private string BaseURL => "https://statistics-api.wildberries.ru/";


        public async Task Execute()
        {

            HttpClient httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", Environment.GetEnvironmentVariable("WB_API_TOKEN"));
            List<BaseRequest> requests = new List<BaseRequest>();
            requests.Add(new StockRequest(httpClient, BaseURL));

            foreach (BaseRequest request in requests)
            {
                await request.Request();
            }
        }
    }
}
