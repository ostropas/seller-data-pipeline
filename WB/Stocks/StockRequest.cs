using System.Web;

namespace MarketplaceAnalytics.WB.Stocks
{
    internal class StockRequest : BaseWBRequest<List<StockModel>>
    {
        public StockRequest(Func<HttpClient> httpClient, WbContext wbContext, LogWriter logWriter) : base(httpClient, wbContext, logWriter)
        {
        }

        protected override async Task AfterRequest(List<StockModel> response)
        {
            if (response == null || response.Count == 0)
            {
                LogWriter.Log("WBStockRequest: empty response");
                return;
            }
            foreach (var item in response)
            {
                item.update_time = DateTime.UtcNow;
            }

            WbContext.ExecuteOperation(() =>
            {
                WbContext.WbStocks.AddRange(response);
                WbContext.SaveChanges();
            });
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "api/v1/supplier/stocks";
            var query = HttpUtility.ParseQueryString(uriBuilder.Query);
            DateTime date = DateTime.UtcNow;
            query["dateTo"] = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
            date = date.AddDays(-1);
            date = date.Date;
            string dateStr = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
            query["dateFrom"] = dateStr ;
            uriBuilder.Query = query.ToString();
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
