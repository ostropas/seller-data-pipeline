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
        public async Task Execute()
        {
            var request = new StockRequest();
            var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", Environment.GetEnvironmentVariable("WB_API_TOKEN"));
            var res = await request.GetRequest(httpClient);

        }
    }
}
