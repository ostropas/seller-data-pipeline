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
            foreach (var item in response)
            {
                item.update_time = DateTime.UtcNow;
            }
            WbContext.WbStocks.AddRange(response);
            await WbContext.SaveChangesAsync();
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "api/v1/supplier/stocks";
            var query = HttpUtility.ParseQueryString(uriBuilder.Query);
            DateTime date = DateTime.UtcNow;
            date = date.AddDays(-1);
            string dateStr = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
            query["dateFrom"] = dateStr ;
            uriBuilder.Query = query.ToString();
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
