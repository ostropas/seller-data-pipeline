using MarketplaceAnalytics.WB.Stocks;

namespace MarketplaceAnalytics.WB
{
    internal class WBRequestsExecutor : IBaseExecutor
    {
        private string BaseURL => "https://statistics-api.wildberries.ru/";

        private string _authKey;

        public WBRequestsExecutor(string authKey)
        {
            _authKey = authKey;
        }

        public async Task Execute()
        {

            HttpClient httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", _authKey);
            List<BaseRequest> requests = new List<BaseRequest>
            {
                new StockRequest(httpClient, BaseURL)
            };

            foreach (BaseRequest request in requests)
            {
                await request.Request();
            }
        }
    }
}
