using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Stocks
{
    internal class StockRequest : BaseOzonPostRequest<StockResponse>
    {
        public StockRequest(HttpClient httpClient, HttpContent? httpContent, OzonContext ozonContext) : base(httpClient, httpContent, ozonContext)
        {
        }

        protected override Task AfterRequest(StockResponse response)
        {
            return Task.CompletedTask;
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "v2/analytics/stock_on_warehouses";
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
