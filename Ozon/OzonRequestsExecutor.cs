using MarketplaceAnalytics.Ozon.Analytics;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Orders;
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

        private HttpClient CreateClient()
        {
            HttpClientHandler clientHandler = new HttpClientHandler();
            clientHandler.ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => { return true; };

            HttpClient httpClient = new HttpClient(clientHandler);
            httpClient.DefaultRequestHeaders.Add("Client-Id", _settings.ClientId);
            httpClient.DefaultRequestHeaders.Add("Api-Key", _settings.ApiKey);
            httpClient.BaseAddress = new UriBuilder(BaseURL).Uri;
            return httpClient;
        }

        public async Task Execute()
        {

            OzonContext ozonContext = null;// new OzonContext (_settings.ConnectionString);

            RelationalDatabaseCreator databaseCreator =
            (RelationalDatabaseCreator)ozonContext.Database.GetService<IDatabaseCreator>();

            if (!ozonContext.OzonStocks.CheckTableExists())
            {
                await databaseCreator.CreateTablesAsync();
            }


            List<ICommand> commands = new List<ICommand>
            {
                //new StockCommand(CreateClient, ozonContext, _logWriter),
                //new DeliveryCommand(CreateClient, ozonContext, _logWriter),
                new AnalyticsCommand(CreateClient, ozonContext, _logWriter),
                //new DailyDeliveryCommand(CreateClient, ozonContext, _logWriter),
                //new OrderCommand(CreateClient, ozonContext, _logWriter)
            };

            List<Task> tasks = commands.Select(c => Task.Run(c.Execute)).ToList();
            await Task.WhenAll(tasks);


            foreach (ICommand item in commands)
            {
                item.Dispose();
            }

            ozonContext.Dispose();
        }
    }
}
