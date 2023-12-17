using MarketplaceAnalytics.Ozon.Analytics;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Orders;
using MarketplaceAnalytics.Ozon.Stocks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.ApiClients.Ozon
{
    internal class OzonApiClient : BaseApiClient
    {
        public OzonApiClient(HttpClient httpClient, ILogger<OzonApiClient> logger) : base(httpClient, logger)
        {
        }

        public async Task<List<StockItemModel>> GetStocks(StockRequestModel request)
        {
            StockResponse response = await PostRequest<StockResponse, StockRequestModel>("v2/analytics/stock_on_warehouses", request);
            if (response != null)
            {
                return response.result.rows;
            }

            return new List<StockItemModel>();
        }

        public async Task<List<AnalyticsResponseItemDataModel>> GetAnalytics(AnalyticsRequestModel request)
        {
            AnalyticsResponseModel response = await PostRequest<AnalyticsResponseModel, AnalyticsRequestModel>("v1/analytics/data", request);
            if (response != null)
            {
                return response.result.data;
            }

            return new();
        }

        public async Task<List<DeliveryItemModel>> GetDeliveryItems(DeliveryRequestModel request)
        {
            DeliveryModel response = await PostRequest<DeliveryModel, DeliveryRequestModel>("v2/posting/fbo/list", request);
            if (response != null)
            {
                return response.result;
            }
            return new();
        }

        public async Task<OrderSupplyResponseModel> GetOrders(OrderSupplyRequestModel request)
        {
            OrderSupplyResponseModel response = await PostRequest<OrderSupplyResponseModel, OrderSupplyRequestModel>("v1/supply-order/list", request);
            return response;
        }

        public async Task<OrderSupplyItemResponseModel> GetOrderItems(OrderSupplyItemRequestModel request)
        {
            OrderSupplyItemResponseModel response = await PostRequest<OrderSupplyItemResponseModel, OrderSupplyItemRequestModel>("v1/supply-order/items", request);
            return response;
        }
    }
}
