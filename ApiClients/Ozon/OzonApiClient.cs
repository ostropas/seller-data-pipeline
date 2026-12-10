using MarketplaceAnalytics.Configurable.Tokens;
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
        internal static readonly Uri BaseAddress = new("https://api-seller.ozon.ru/");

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

        internal static readonly TimeSpan ReportCheckInterval = TimeSpan.FromMinutes(1);
        internal const int MaxReportChecks = 10;

        internal async Task<Uri> WaitForReportFile(string code, TimeProvider timeProvider)
        {
            for (int check = 1; check <= MaxReportChecks; check++)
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

                if (!string.IsNullOrEmpty(response.result.error))
                {
                    throw new InvalidOperationException($"Ozon could not build report {code}: {response.result.error}");
                }

                if (!string.IsNullOrEmpty(response.result.file))
                {
                    return new Uri(response.result.file);
                }

                if (check < MaxReportChecks)
                {
                    await Task.Delay(ReportCheckInterval, timeProvider);
                }
            }

            throw new TimeoutException($"Ozon report {code} was not ready after {MaxReportChecks} checks a minute apart");
        }

        public class OzonApiClientFactory
        {
            internal const string HttpClientName = "ozon-store";

            private readonly IHttpClientFactory _httpClientFactory;
            private readonly ILogger<OzonApiClient> _logger;

            public OzonApiClientFactory(IHttpClientFactory httpClientFactory, ILogger<OzonApiClient> logger)
            {
                _httpClientFactory = httpClientFactory;
                _logger = logger;
            }

            internal OzonApiClient Create(OzonTokensModel token)
            {
                HttpClient httpClient = _httpClientFactory.CreateClient(HttpClientName);
                httpClient.DefaultRequestHeaders.Add("Client-Id", token.ClientId);
                httpClient.DefaultRequestHeaders.Add("Api-Key", token.ApiKey);
                return new OzonApiClient(httpClient, _logger);
            }
        }
    }
}
