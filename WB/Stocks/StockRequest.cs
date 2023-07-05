using System.Web;

namespace MarketplaceAnalytics.WB.Stocks
{
    internal class StockRequest : BaseWBRequest<List<StockModel>>
    {
        public StockRequest(HttpClient httpClient, WbContext wbContext) : base(httpClient, wbContext)
        {
        }

        protected override async Task AfterRequest(List<StockModel> response)
        {
            WbContext.WbStocks.AddRange(response);
            await WbContext.SaveChangesAsync();
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "api/v1/supplier/stocks";
            var query = HttpUtility.ParseQueryString(uriBuilder.Query);
            query["dateFrom"] = "2019-06-20";
            uriBuilder.Query = query.ToString();
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
