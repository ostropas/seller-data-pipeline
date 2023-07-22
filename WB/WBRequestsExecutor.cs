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
                new StockRequest(httpClient, wbContext, _logWriter),
                new SaleRequest(httpClient, wbContext, _logWriter)
            };

            List<ICommand> commands = new List<ICommand>()
            {
                new ReportDetailCommand(httpClient, wbContext, _logWriter)
            };

            foreach (var command in commands)
            {
                await command.Execute();
            }

            
            foreach (BaseRequest request in requests)
            {
                await RequestHelper.TryRunRequest(request);
            }

            httpClient.Dispose();
            wbContext.Dispose();
        }
    }
}
