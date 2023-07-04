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

        protected override string GetURL()
        {
            var uriBuilder = new UriBuilder(BaseURL);
            uriBuilder.Path = "api/v1/supplier/stocks";
            var query = HttpUtility.ParseQueryString(uriBuilder.Query);
            query["dateFrom"] = "2019-06-20";
            uriBuilder.Query = query.ToString();
            return uriBuilder.ToString();
        }
    }
}
