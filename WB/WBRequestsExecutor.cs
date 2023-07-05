using MarketplaceAnalytics.WB.Stocks;

namespace MarketplaceAnalytics.WB
{
    internal class WBRequestsExecutor : IBaseExecutor
    {
        private string BaseURL => "https://statistics-api.wildberries.ru/";

        private WbSettings _settings;

        public WBRequestsExecutor(WbSettings settings)
        {
            _settings = settings;
        }

        public async Task Execute()
        {

            HttpClient httpClient = new HttpClient();
            WbContext wbContext = new WbContext(_settings.ConnectionString);
            httpClient.DefaultRequestHeaders.Add("Authorization", _settings.AuthKey);
            httpClient.BaseAddress = new Uri(BaseURL);
            List<BaseRequest> requests = new List<BaseRequest>
            {
                new StockRequest(httpClient, wbContext)
            };

            foreach (BaseRequest request in requests)
            {
                await request.Request();
            }

            httpClient.Dispose();
            wbContext.Dispose();
        }
    }
}
