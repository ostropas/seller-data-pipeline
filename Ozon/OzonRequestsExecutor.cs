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

        public OzonRequestsExecutor(OzonSettings settings)
        {
            _settings = settings;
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
                new StockCommand(httpClient, ozonContext),
                new DeliveryCommand(httpClient, ozonContext),
                new AnalyticsCommand(httpClient, ozonContext),
                new DailyDeliveryCommand(httpClient, ozonContext)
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
