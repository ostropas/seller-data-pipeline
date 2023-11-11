using MarketplaceAnalytics.WB.Campaigns;
using MarketplaceAnalytics.WB.MpStatPrices;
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

        private HttpClient CreateMpStatClient()
        {
            HttpClient httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("X-Mpstats-TOKEN", _settings.MpStatApiKey);
            httpClient.BaseAddress = new Uri("https://mpstats.io");
            return httpClient;
        }

        private HttpClient CreateAdvertClient()
        {
            HttpClient httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_settings.AdvertApiKey}");
            httpClient.BaseAddress = new Uri("https://advert-api.wb.ru");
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

            if (!string.IsNullOrEmpty(_settings.MpStatApiKey))
            {
                commands.Add(new RequestWrapper(new MpStatPricesRequest(CreateMpStatClient, wbContext, _logWriter, "<seller-1>")));
                commands.Add(new RequestWrapper(new MpStatPricesRequest(CreateMpStatClient, wbContext, _logWriter, "<seller-2>")));
            }

            if (!string.IsNullOrEmpty(_settings.AdvertApiKey))
            {
                commands.Add(new CampaignCommand(CreateAdvertClient, wbContext, _logWriter));
            }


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
