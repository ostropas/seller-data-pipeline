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

        public async Task Execute()
        {

            WbContext wbContext = null;


            List<ICommand> commands = new List<ICommand>()
            {
            };

            if (!string.IsNullOrEmpty(_settings.MpStatApiKey))
            {
                //commands.Add(new RequestWrapper(new MpStatPricesRequest(CreateMpStatClient, wbContext, _logWriter, "<seller-1>")));
                //commands.Add(new RequestWrapper(new MpStatPricesRequest(CreateMpStatClient, wbContext, _logWriter, "<seller-2>")));
            }


            List<Task> tasks = commands.Select(c => Task.Run(c.Execute)).ToList();
            await Task.WhenAll(tasks);


            wbContext.Dispose();
        }
    }
}
