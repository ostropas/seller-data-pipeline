using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace MarketplaceAnalytics.WB.Stocks
{
    internal class StockRequest : BaseWBRequest<List<StockModel>>
    {
        public StockRequest(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl)
        {
        }

        protected override void AfterRequest(List<StockModel> response)
        {
            string m = "";
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder(BaseUrl);
            uriBuilder.Path = "api/v1/supplier/stocks";
            var query = HttpUtility.ParseQueryString(uriBuilder.Query);
            query["dateFrom"] = "2019-06-20";
            uriBuilder.Query = query.ToString();
            return uriBuilder.ToString();
        }
    }
}
