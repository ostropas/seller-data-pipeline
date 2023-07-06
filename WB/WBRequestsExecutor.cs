using MarketplaceAnalytics.WB.Sales;
using MarketplaceAnalytics.WB.Stocks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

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

            RelationalDatabaseCreator databaseCreator =
            (RelationalDatabaseCreator)wbContext.Database.GetService<IDatabaseCreator>();

            if (!wbContext.WbStocks.CheckTableExists())
            {
                await databaseCreator.CreateTablesAsync();
            }

            httpClient.DefaultRequestHeaders.Add("Authorization", _settings.AuthKey);
            httpClient.BaseAddress = new Uri(BaseURL);
            List<BaseRequest> requests = new List<BaseRequest>
            {
                new StockRequest(httpClient, wbContext),
                new SaleRequest(httpClient, wbContext)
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
