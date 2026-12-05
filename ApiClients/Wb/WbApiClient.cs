using MarketplaceAnalytics.WB.Orders;
using MarketplaceAnalytics.WB.ReportDetail;
using MarketplaceAnalytics.WB.Sales;
using MarketplaceAnalytics.WB.Stocks;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.ApiClients.Wb
{
    public class WbApiClient : BaseApiClient
    {
        public WbApiClient(HttpClient httpClient, ILogger<WbApiClient> logger) : base(httpClient, logger)
        {
        }

        public async Task<List<ReportModel>> GetReports(long rrid, int daysRange)
        {
            List<ReportModel>? res = await GetRequest<List<ReportModel>>("api/v5/supplier/reportDetailByPeriod", opt =>
            {

                DateTime date = DateTime.UtcNow.Date;
                opt["dateTo"] = string.Format("{0:yyyy-MM-dd}", date);
                date = date.AddDays(-daysRange);
                string dateStr = string.Format("{0:yyyy-MM-dd}", date);
                opt["dateFrom"] = dateStr ;
                opt["limit"] = "100000";
                opt["rrdid"] = rrid.ToString();
            });

            if (res != null)
            {
                return res;
            }
            return new();
        }

        public async Task<List<StockModel>> GetStocks(int daysOffset)
        {
            List<StockModel>? res = await GetRequest<List<StockModel>>("api/v1/supplier/stocks", query =>
            {
                DateTime date = DateTime.UtcNow;
                query["dateTo"] = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
                date = date.AddDays(-daysOffset);
                date = date.Date;
                string dateStr = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
                query["dateFrom"] = dateStr;
            });

            if (res != null)
            {
                return res;
            }
            return new();
        }

        public async Task<List<SaleModel>> GetSales(int daysOffset)
        {

            List<SaleModel>? res = await GetRequest<List<SaleModel>>("api/v1/supplier/sales", query =>
            {
                DateTime date = DateTime.UtcNow.Date;
                query["dateTo"] = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
                date = date.AddDays(-daysOffset);
                string dateStr = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
                query["dateFrom"] = dateStr ;
            });

            if (res != null)
            {
                return res;
            }
            return new();
        }

        public async Task<List<OrderModel>> GetOrders(int daysOffset)
        {

            List<OrderModel>? res = await GetRequest<List<OrderModel>>("api/v1/supplier/orders", query =>
            {
                DateTime date = DateTime.UtcNow.Date;
                query["dateTo"] = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
                date = date.AddDays(-daysOffset);
                string dateStr = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
                query["dateFrom"] = dateStr ;
            });

            if (res != null)
            {
                return res;
            }
            return new();
        }

        public class WbApiClientFactory
        {
            private ILogger<WbApiClient> _logger;

            public WbApiClientFactory(ILogger<WbApiClient> logger)
            {
                _logger = logger;
            }

            public WbApiClient Create(HttpClient client)
            {
                return new WbApiClient(client, _logger);
            }
        }
    }
}
