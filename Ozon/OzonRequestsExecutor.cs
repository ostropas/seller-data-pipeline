using MarketplaceAnalytics.Ozon.Stocks;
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
            httpClient.DefaultRequestHeaders.Add("Client-Id", _settings.ClientId);
            httpClient.DefaultRequestHeaders.Add("Api-Key", _settings.ApiKey);
            httpClient.BaseAddress = new UriBuilder(BaseURL).Uri;

            List<ICommand> requests = new List<ICommand>
            {
                //new StockRequest(httpClient, null, ozonContext)
            };

            foreach (BaseRequest request in requests)
            {
                await request.Request();
            }

            httpClient.Dispose();
            ozonContext.Dispose();
        }
    }
}
