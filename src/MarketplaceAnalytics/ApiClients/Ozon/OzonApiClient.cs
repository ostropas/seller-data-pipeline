using MarketplaceAnalytics.Configurable.Tokens;
using MarketplaceAnalytics.Ozon.Analytics;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Orders;
using MarketplaceAnalytics.Ozon.Postings;
using MarketplaceAnalytics.Ozon.Reports;
using MarketplaceAnalytics.Ozon.Stocks;
using Microsoft.Extensions.DependencyInjection;

namespace MarketplaceAnalytics.ApiClients.Ozon
{
    public class OzonApiClient : BaseApiClient
    {
        internal static readonly Uri BaseAddress = new("https://api-seller.ozon.ru/");
        internal const int PageSize = 1000;

        public OzonApiClient(HttpClient httpClient) : base(httpClient)
        {
        }

        public async Task<List<TItem>> GetStocks<TItem>(int offset, CancellationToken cancellationToken) where TItem : StockItemModel
        {
            var request = new
            {
                limit = PageSize,
                offset,
                warehouse_type = "ALL"
            };

            StockResponse<TItem> response = await PostRequest<StockResponse<TItem>>("v2/analytics/stock_on_warehouses", request, cancellationToken);
            return response.result.rows;
        }

        public async Task<List<AnalyticsResponseItemDataModel>> GetAnalytics(AnalyticsRequestModel request, CancellationToken cancellationToken)
        {
            AnalyticsResponseModel response = await PostRequest<AnalyticsResponseModel>("v1/analytics/data", request, cancellationToken);
            return response.result.data;
        }

        public async Task<List<T>> GetDeliveryItems<T>(int offset, DateTime now, int daysOffset, CancellationToken cancellationToken)
        {
            DateTime dateTime = now.Date;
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
                limit = PageSize
            };


            BaseDeliveryModel<T> response = await PostRequest<BaseDeliveryModel<T>>("v2/posting/fbo/list", requestModel, cancellationToken);
            return response.result;
        }

        public async Task<OrderSupplyResponseModel> GetOrders(OrderSupplyRequestModel request, CancellationToken cancellationToken)
        {
            return await PostRequest<OrderSupplyResponseModel>("v1/supply-order/list", request, cancellationToken);
        }

        public async Task<OrderSupplyItemResponseModel> GetOrderItems(OrderSupplyItemRequestModel request, CancellationToken cancellationToken)
        {
            return await PostRequest<OrderSupplyItemResponseModel>("v1/supply-order/items", request, cancellationToken);
        }

        public async Task<string> CreatePostingReport(DateTime start, DateTime end, CancellationToken cancellationToken)
        {
            PostingCreateResponseModel response = await PostRequest<PostingCreateResponseModel>("v1/report/postings/create",
                PostingCreateRequestModel.CreateRequestModel(start, end), cancellationToken);
            if (response.code != -1)
            {
                throw new InvalidOperationException($"Ozon v1/report/postings/create answered with error code {response.code}");
            }

            return string.IsNullOrEmpty(response.result?.code)
                ? throw new InvalidDataException("Ozon v1/report/postings/create returned no report code")
                : response.result.code;
        }

        internal static readonly TimeSpan ReportCheckInterval = TimeSpan.FromMinutes(1);
        internal const int MaxReportChecks = 10;

        internal async Task<Uri> WaitForReportFile(string code, TimeProvider timeProvider, CancellationToken cancellationToken)
        {
            for (int check = 1; check <= MaxReportChecks; check++)
            {
                ReportResponseModel response = await PostRequest<ReportResponseModel>("/v1/report/info",
                    new ReportRequestModel()
                    {
                        code = code
                    }, cancellationToken);

                if (!string.IsNullOrEmpty(response.result.error))
                {
                    throw new InvalidOperationException($"Ozon could not build report {code}: {ErrorText(response.result.error)}");
                }

                if (!string.IsNullOrEmpty(response.result.file))
                {
                    return new Uri(response.result.file);
                }

                if (check < MaxReportChecks)
                {
                    await Task.Delay(ReportCheckInterval, timeProvider, cancellationToken);
                }
            }

            throw new TimeoutException($"Ozon report {code} was not ready after {MaxReportChecks} checks a minute apart");
        }

        public class OzonApiClientFactory
        {
            internal const string HttpClientName = "ozon-store";

            private readonly IHttpClientFactory _httpClientFactory;

            public OzonApiClientFactory(IHttpClientFactory httpClientFactory)
            {
                _httpClientFactory = httpClientFactory;
            }

            internal OzonApiClient Create(OzonTokensModel token)
            {
                HttpClient httpClient = _httpClientFactory.CreateClient(HttpClientName);
                httpClient.DefaultRequestHeaders.Add("Client-Id", token.ClientId);
                httpClient.DefaultRequestHeaders.Add("Api-Key", token.ApiKey);
                return new OzonApiClient(httpClient);
            }
        }
    }
}
