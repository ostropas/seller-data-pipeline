using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Stocks
{
    internal class StockRequest : BaseOzonPostRequest<StockResponse>
    {
        public StockRequest(Func<HttpClient> httpClient, HttpContent? httpContent, OzonContext ozonContext, LogWriter logWriter) : base(httpClient, httpContent, ozonContext, logWriter)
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
