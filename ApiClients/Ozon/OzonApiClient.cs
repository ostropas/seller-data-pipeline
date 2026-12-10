using MarketplaceAnalytics.Ozon.Analytics;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Orders;
using MarketplaceAnalytics.Ozon.Postings;
using MarketplaceAnalytics.Ozon.Reports;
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

        public async Task<List<TItem>> GetStocks<TItem>(int offset) where TItem : StockItemModel
        {
            var request = new
            {
                limit = 1000,
                offset,
                warehouse_type = "ALL"
            };

            StockResponse<TItem>? response = await PostRequest<StockResponse<TItem>>("v2/analytics/stock_on_warehouses", request);
            if (response != null)
            {
                return response.result.rows;
            }

            return new List<TItem>();
        }

        public async Task<List<AnalyticsResponseItemDataModel>> GetAnalytics(AnalyticsRequestModel request)
        {
            AnalyticsResponseModel? response = await PostRequest<AnalyticsResponseModel>("v1/analytics/data", request);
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
                    to = RequestHelpers.ConvertDateToCorretOzonFormat(dateTime),
                    since = RequestHelpers.ConvertDateToCorretOzonFormat(dateTime.AddDays(-daysOffset))
                },
                with = new
                {
                    analytics_data = true,
                    financial_data = true
                },
                limit = 1000
            };


            BaseDeliveryModel<T>? response = await PostRequest<BaseDeliveryModel<T>>("v2/posting/fbo/list", requestModel);
            if (response != null)
            {
                return response.result;
            }
            return new();
        }

        public async Task<OrderSupplyResponseModel> GetOrders(OrderSupplyRequestModel request)
        {
            OrderSupplyResponseModel? response = await PostRequest<OrderSupplyResponseModel>("v1/supply-order/list", request);
            return response ?? throw new InvalidOperationException("Ozon v1/supply-order/list request failed");
        }

        public async Task<OrderSupplyItemResponseModel> GetOrderItems(OrderSupplyItemRequestModel request)
        {
            OrderSupplyItemResponseModel? response = await PostRequest<OrderSupplyItemResponseModel>("v1/supply-order/items", request);
            return response ?? throw new InvalidOperationException("Ozon v1/supply-order/items request failed");
        }

        public async Task<string?> CreatePostingReport(DateTime start, DateTime end)
        {
            PostingCreateResponseModel? response = await PostRequest<PostingCreateResponseModel>("v1/report/postings/create", 
                PostingCreateRequestModel.CreateRequestModel(start, end));
            if (response is null)
            {
                throw new InvalidOperationException("Ozon v1/report/postings/create request failed");
            }
            if (response.code != -1)
            {
                return null;
            }
            return response.result.code;
        }

        public async Task<string> LoadReport(string code)
        {
            string file = ""; 

            int count = 0;
            while (count++ < 10)
            {
                ReportResponseModel? response = await PostRequest<ReportResponseModel>("/v1/report/info",
                    new ReportRequestModel()
                    {
                        code = code
                    });
                
                
                if (response is null)
                {
                    throw new InvalidOperationException("Ozon v1/report/info request failed");
                }

                if (response.result.error != "")
                {
                    if (!string.IsNullOrEmpty(response.result.error))
                    {
                       _logger.Log(LogLevel.Error, $"LoadReport error: {response.result.error}"); 
                    }

                    return "";
                }

                if (response.result.file == "")
                {
                    await Task.Delay(TimeSpan.FromMinutes(1));
                    continue;
                }

                file = response.result.file;
                break;
            }

            string fileContent = "";

            count = 0;
            HttpClient httpClient = new HttpClient();
            Uri uri = new Uri(file);
            while (count++ < 10)
            {
                HttpResponseMessage fileResponse = await httpClient.GetAsync(uri);
                if (!fileResponse.IsSuccessStatusCode)
                {
                    await Task.Delay(TimeSpan.FromMinutes(1));
                    continue;
                }
                fileContent = await fileResponse.Content.ReadAsStringAsync();
                break;
            }
            httpClient.Dispose();

            return fileContent;
        }

        public class OzonApiClientFactory
        {
            private ILogger<OzonApiClient> _logger;

            public OzonApiClientFactory(ILogger<OzonApiClient> logger)
            {
                _logger = logger;
            }

            public OzonApiClient Create(HttpClient client)
            {
                return new OzonApiClient(client, _logger);
            }
        }
    }
}
