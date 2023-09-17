using MarketplaceAnalytics.WB.Orders;
using MarketplaceAnalytics.WB.ReportDetail;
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
        private LogWriter _logWriter;

        public WBRequestsExecutor(WbSettings settings, LogWriter logWriter)
        {
            _settings = settings;
            _logWriter = logWriter;
        }

        private HttpClient CreateClient()
        {
            HttpClient httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", _settings.AuthKey);
            httpClient.BaseAddress = new Uri(BaseURL);
            return httpClient;
        }

        public async Task Execute()
        {

            WbContext wbContext = new WbContext(_settings.ConnectionString);

            RelationalDatabaseCreator databaseCreator =
            (RelationalDatabaseCreator)wbContext.Database.GetService<IDatabaseCreator>();

            if (!wbContext.WbStocks.CheckTableExists())
            {
                await databaseCreator.CreateTablesAsync();
            }

            List<ICommand> commands = new List<ICommand>()
            {
                new ReportDetailCommand(CreateClient, wbContext, _logWriter),
                new RequestWrapper(new StockRequest(CreateClient, wbContext, _logWriter)),
                new RequestWrapper(new SaleRequest(CreateClient, wbContext, _logWriter)),
                new RequestWrapper(new OrderRequest(CreateClient, wbContext, _logWriter))
            };


            List<Task> tasks = commands.Select(c => Task.Run(c.Execute)).ToList();
            await Task.WhenAll(tasks);

            foreach (ICommand item in commands)
            {
                item.Dispose();
            }

            wbContext.Dispose();
        }
    }
}
