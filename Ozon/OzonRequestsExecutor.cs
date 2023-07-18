using MarketplaceAnalytics.Ozon.Analytics;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Stocks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon
{
    internal class OzonRequestsExecutor : IBaseExecutor
    {
        private string BaseURL => "https://api-seller.ozon.ru/";

        private OzonSettings _settings;
        private LogWriter _logWriter;

        public OzonRequestsExecutor(OzonSettings settings, LogWriter logWriter)
        {
            _settings = settings;
            _logWriter = logWriter;
        }

        public async Task Execute()
        {

            HttpClient httpClient = new HttpClient();
            OzonContext ozonContext = new OzonContext (_settings.ConnectionString);

            RelationalDatabaseCreator databaseCreator =
            (RelationalDatabaseCreator)ozonContext.Database.GetService<IDatabaseCreator>();

            if (!ozonContext.OzonStocks.CheckTableExists())
            {
                await databaseCreator.CreateTablesAsync();
            }

            httpClient.DefaultRequestHeaders.Add("Client-Id", _settings.ClientId);
            httpClient.DefaultRequestHeaders.Add("Api-Key", _settings.ApiKey);
            httpClient.BaseAddress = new UriBuilder(BaseURL).Uri;

            List<ICommand> commands = new List<ICommand>
            {
                new StockCommand(httpClient, ozonContext, _logWriter),
                new DeliveryCommand(httpClient, ozonContext, _logWriter),
                new AnalyticsCommand(httpClient, ozonContext, _logWriter),
                new DailyDeliveryCommand(httpClient, ozonContext, _logWriter)
            };

            foreach (ICommand command in commands)
            {
                await command.Execute();
            }

            httpClient.Dispose();
            ozonContext.Dispose();
        }
    }
}
