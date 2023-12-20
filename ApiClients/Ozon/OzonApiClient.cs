using MarketplaceAnalytics.Ozon.Analytics;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Orders;
using MarketplaceAnalytics.Ozon.Stocks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.ApiClients.Ozon
{
    public class OzonApiClient : BaseApiClient
    {
        public OzonApiClient(HttpClient httpClient, ILogger<OzonApiClient> logger) : base(httpClient, logger)
        {
        }

        public async Task<List<StockItemModel>> GetStocks(int offset)
        {
            var request = new
            {
                limit = 1000,
                offset,
                warehouse_type = "ALL"
            };

            StockResponse response = await PostRequest<StockResponse>("v2/analytics/stock_on_warehouses", request);
            if (response != null)
            {
                return response.result.rows;
            }

            return new List<StockItemModel>();
        }

        public async Task<List<AnalyticsResponseItemDataModel>> GetAnalytics(AnalyticsRequestModel request)
        {
            AnalyticsResponseModel response = await PostRequest<AnalyticsResponseModel>("v1/analytics/data", request);
            if (response != null)
            {
                return response.result.data;
            }

            return new();
        }

        public async Task<List<T>> GetDeliveryItems<T>(int offset, int daysOffset)
        {
            DateTime dateTime = DateTime.UtcNow.Date;
            var requestModel = new
            {
                offset,
                filter = new
                {
                    to = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", dateTime),
                    since = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", dateTime.AddDays(-daysOffset))
                },
                with = new
                {
                    analytics_data = true,
                    financial_data = true
                },
                limit = 1000
            };


            BaseDeliveryModel<T> response = await PostRequest<BaseDeliveryModel<T>>("v2/posting/fbo/list", requestModel);
            if (response != null)
            {
                return response.result;
            }
            return new();
        }

        public async Task<OrderSupplyResponseModel> GetOrders(OrderSupplyRequestModel request)
        {
            OrderSupplyResponseModel response = await PostRequest<OrderSupplyResponseModel>("v1/supply-order/list", request);
            return response;
        }

        public async Task<OrderSupplyItemResponseModel> GetOrderItems(OrderSupplyItemRequestModel request)
        {
            OrderSupplyItemResponseModel response = await PostRequest<OrderSupplyItemResponseModel>("v1/supply-order/items", request);
            return response;
        }
    }
}
