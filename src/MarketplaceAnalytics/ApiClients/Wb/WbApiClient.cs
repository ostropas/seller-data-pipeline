using MarketplaceAnalytics.Configurable.Tokens;
using MarketplaceAnalytics.WB.Orders;
using MarketplaceAnalytics.WB.ReportDetail;
using MarketplaceAnalytics.WB.Sales;
using MarketplaceAnalytics.WB.Stocks;

namespace MarketplaceAnalytics.ApiClients.Wb
{
    public class WbApiClient : BaseApiClient
    {
        internal static readonly Uri BaseAddress = new("https://statistics-api.wildberries.ru/");

        public WbApiClient(HttpClient httpClient) : base(httpClient)
        {
        }

        public async Task<List<ReportModel>> GetReports(long rrid, DateTime now, int daysRange, CancellationToken cancellationToken)
        {
            // Past the last rrdid Wildberries answers with null or 204 instead of an empty list.
            List<ReportModel>? res = await GetRequestOrNoContent<List<ReportModel>>("api/v5/supplier/reportDetailByPeriod", opt =>
            {
                DateTime date = now.Date;
                opt["dateTo"] = string.Format("{0:yyyy-MM-dd}", date);
                date = date.AddDays(-daysRange);
                string dateStr = string.Format("{0:yyyy-MM-dd}", date);
                opt["dateFrom"] = dateStr ;
                opt["limit"] = "100000";
                opt["rrdid"] = rrid.ToString();
            }, cancellationToken);

            return res ?? [];
        }

        public async Task<List<StockModel>> GetStocks(DateTime now, int daysOffset, CancellationToken cancellationToken)
        {
            List<StockModel> res = await GetRequest<List<StockModel>>("api/v1/supplier/stocks", query =>
            {
                DateTime date = now;
                query["dateTo"] = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
                date = date.AddDays(-daysOffset);
                date = date.Date;
                string dateStr = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
                query["dateFrom"] = dateStr;
            }, cancellationToken);

            return res;
        }

        public async Task<List<SaleModel>> GetSales(DateTime now, int daysOffset, CancellationToken cancellationToken)
        {

            List<SaleModel> res = await GetRequest<List<SaleModel>>("api/v1/supplier/sales", query =>
            {
                DateTime date = now.Date;
                query["dateTo"] = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
                date = date.AddDays(-daysOffset);
                string dateStr = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
                query["dateFrom"] = dateStr ;
            }, cancellationToken);

            return res;
        }

        public async Task<List<OrderModel>> GetOrders(DateTime now, int daysOffset, CancellationToken cancellationToken)
        {

            List<OrderModel> res = await GetRequest<List<OrderModel>>("api/v1/supplier/orders", query =>
            {
                DateTime date = now.Date;
                query["dateTo"] = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
                date = date.AddDays(-daysOffset);
                string dateStr = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
                query["dateFrom"] = dateStr ;
            }, cancellationToken);

            return res;
        }

        public class WbApiClientFactory
        {
            internal const string HttpClientName = "wb-store";

            private readonly IHttpClientFactory _httpClientFactory;

            public WbApiClientFactory(IHttpClientFactory httpClientFactory)
            {
                _httpClientFactory = httpClientFactory;
            }

            internal WbApiClient Create(WbTokensModel token)
            {
                HttpClient httpClient = _httpClientFactory.CreateClient(HttpClientName);
                httpClient.DefaultRequestHeaders.Add("Authorization", token.AuthKey);
                return new WbApiClient(httpClient);
            }
        }
    }
}
