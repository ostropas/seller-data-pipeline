using System.Web;

namespace MarketplaceAnalytics.WB.Stocks
{
    internal class StockRequest : BaseWBRequest<List<StockModel>>
    {
        public StockRequest(HttpClient httpClient, string baseUrl, WbContext wbContext) : base(httpClient, baseUrl, wbContext)
        {
        }

        protected override void AfterRequest(List<StockModel> response)
        {
            WbContext.Stocks.AddRange(response);
            WbContext.SaveChanges();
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
