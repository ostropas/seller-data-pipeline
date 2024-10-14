using MarketplaceAnalytics;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Configurable;
using MarketplaceAnalytics.Configurable.Tokens;
using MarketplaceAnalytics.Ozon.Stocks;
using Microsoft.Extensions.Logging;

partial class Program
{
    public class ConfigurableExecutor : ICommandsExecutor
    {
        private readonly ConfigurableContext configurableContext;
        private readonly WbApiClient.WbApiClientFactory _wbcApiClientFactory;
        private readonly OzonApiClient.OzonApiClientFactory _ozonApiClientFactory;
        private readonly ILogger<ConfigurableExecutor> _logger;

        public ConfigurableExecutor(ConfigurableContext configurableContext, WbApiClient.WbApiClientFactory wbcApiClientFactory, OzonApiClient.OzonApiClientFactory ozonApiClientFactory, ILogger<ConfigurableExecutor> logger)
        {
            this.configurableContext = configurableContext;
            _wbcApiClientFactory = wbcApiClientFactory;
            _ozonApiClientFactory = ozonApiClientFactory;
            _logger = logger;
        }

        public async Task ExecuteCommands(List<string> filter)
        {
            await StocksOzon(configurableContext.OzonTokens);
            await StocksWb(configurableContext.WbTokens);
        }

        private async Task StocksOzon(IEnumerable<OzonTokensModel> ozonTokensModel)
        {
            foreach (OzonTokensModel token in ozonTokensModel)
            {
                try
                {
                    AdditionalInfo additionalInfo = new AdditionalInfo(token.Name);
                    OzonApiClient apiClient = _ozonApiClientFactory.Create(CreateClientOzonHttpClient(token));

                    int offset = 0;
                    List<StockItemModel> items = new List<StockItemModel>();

                    int maxCount = 100;
                    while (true && maxCount-- > 0)
                    {
                        List<StockItemModel> res = await apiClient.GetStocks(offset);
                        if (res.Count == 0)
                        {
                            break;
                        }

                        items.AddRange(res);
                        offset += 1000;
                    }
                    additionalInfo.AddAdditionalInfo(items.Cast<IAdditionalModelInfo>());
                    await configurableContext.OzonStocks.AddRangeAsync(items);
                    await configurableContext.SaveChangesAsync();
                }
                catch (Exception e)
                {
                    _logger.LogError(e.Message);    
                }
            }
        }

        private async Task StocksWb(IEnumerable<WbTokensModel> wbTokensModels)
        {
            foreach (WbTokensModel token in wbTokensModels)
            {
                try
                {
                    AdditionalInfo additionalInfo = new AdditionalInfo(token.Name);
                    WbApiClient apiClient = _wbcApiClientFactory.Create(CreateClientWbHttpClient(token));
                    List<MarketplaceAnalytics.WB.Stocks.StockModel> res = await apiClient.GetStocks(1);
                    additionalInfo.AddAdditionalInfo(res);
                    await configurableContext.WbStocks.AddRangeAsync(res);
                    await configurableContext.SaveChangesAsync();
                }
                catch (Exception e)
                {
                    _logger.LogError(e.Message);    
                }
            }
        }

        private HttpClient CreateClientOzonHttpClient(OzonTokensModel tokensModel)
        {
            HttpClient httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Client-Id", tokensModel.ClientId);
            httpClient.DefaultRequestHeaders.Add("Api-Key", tokensModel.ApiKey);
            httpClient.BaseAddress = new Uri("https://api-seller.ozon.ru/");
            return httpClient;
        }

        private HttpClient CreateClientWbHttpClient(WbTokensModel tokensModel)
        {
            HttpClient httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", tokensModel.AuthKey);
            httpClient.BaseAddress = new Uri("https://statistics-api.wildberries.ru/");
            return httpClient;
        }
    }
}

