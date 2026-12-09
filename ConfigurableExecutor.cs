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

        public async Task<RunResult> ExecuteCommands(IReadOnlyCollection<string> groups, CancellationToken cancellationToken)
        {
            if (groups.Count > 0)
            {
                _logger.LogWarning("Multi-store mode collects stocks only; --groups is ignored");
            }

            List<string> failedStores = [];
            await StocksOzon(configurableContext.OzonTokens, failedStores, cancellationToken);
            await StocksWb(configurableContext.WbTokens, failedStores, cancellationToken);
            await configurableContext.SaveChangesAsync(cancellationToken);

            if (failedStores.Count == 0)
            {
                _logger.LogInformation("Run finished: stocks collected for every store");
                return RunResult.Succeeded;
            }

            _logger.LogError("Run finished with failures: stocks failed for {FailedStores}", string.Join(", ", failedStores));
            return RunResult.CommandsFailed;
        }

        private async Task StocksOzon(IEnumerable<OzonTokensModel> ozonTokensModel, List<string> failedStores, CancellationToken cancellationToken)
        {
            foreach (OzonTokensModel token in ozonTokensModel)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    AdditionalInfo additionalInfo = new AdditionalInfo(token.Name, token.GroupName);
                    OzonApiClient apiClient = _ozonApiClientFactory.Create(CreateClientOzonHttpClient(token));

                    int offset = 0;
                    List<ConfigurableStockItemModel> items = new List<ConfigurableStockItemModel>();

                    int maxCount = 100;
                    while (true && maxCount-- > 0)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        List<ConfigurableStockItemModel> res = (await apiClient.GetStocks(offset)).
                            Cast<ConfigurableStockItemModel>().ToList();
                        if (res.Count == 0)
                        {
                            break;
                        }

                        items.AddRange(res);
                        offset += 1000;
                    }
                    additionalInfo.AddAdditionalInfo(items);
                    additionalInfo.AddAdditionalGroupInfo(items);
                    await configurableContext.OzonStocks.AddRangeAsync(items, cancellationToken);
                }
                catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    failedStores.Add($"Ozon {token.Name}");
                    _logger.LogError(e, "Stocks failed for Ozon store {Store}", token.Name);
                }
            }
        }

        private async Task StocksWb(IEnumerable<WbTokensModel> wbTokensModels, List<string> failedStores, CancellationToken cancellationToken)
        {
            foreach (WbTokensModel token in wbTokensModels)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    AdditionalInfo additionalInfo = new AdditionalInfo(token.Name, token.GroupName);
                    WbApiClient apiClient = _wbcApiClientFactory.Create(CreateClientWbHttpClient(token));
                    var res = (await apiClient.GetStocks(1)).Cast<MarketplaceAnalytics.WB.Stocks.ConfigurableStockItemModel>();
                    additionalInfo.AddAdditionalInfo(res);
                    additionalInfo.AddAdditionalGroupInfo(res);
                    await configurableContext.WbStocks.AddRangeAsync(res, cancellationToken);
                }
                catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    failedStores.Add($"Wildberries {token.Name}");
                    _logger.LogError(e, "Stocks failed for Wildberries store {Store}", token.Name);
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

