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

        protected override void AfterRequest(StockResponse response)
        {
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "v1/report/stock/create";
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
