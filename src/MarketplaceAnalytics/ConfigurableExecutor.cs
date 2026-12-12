using MarketplaceAnalytics.ApiClients;
using MarketplaceAnalytics;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Configurable;
using MarketplaceAnalytics.Configurable.Tokens;
using MarketplaceAnalytics.Ozon.Stocks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

partial class Program
{
    public class ConfigurableExecutor : ICommandsExecutor
    {
        private readonly ConfigurableContext configurableContext;
        private readonly WbApiClient.WbApiClientFactory _wbcApiClientFactory;
        private readonly OzonApiClient.OzonApiClientFactory _ozonApiClientFactory;
        private readonly ILogger<ConfigurableExecutor> _logger;
        private readonly TimeProvider _timeProvider;
        private readonly RunStart _runStart;

        public ConfigurableExecutor(ConfigurableContext configurableContext, WbApiClient.WbApiClientFactory wbcApiClientFactory, OzonApiClient.OzonApiClientFactory ozonApiClientFactory, ILogger<ConfigurableExecutor> logger,
            TimeProvider timeProvider, RunStart runStart)
        {
            _timeProvider = timeProvider;
            _runStart = runStart;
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
            // Loaded up front: each store is written while the loop runs, and one connection cannot read and write at once.
            List<OzonTokensModel> ozonTokens = await configurableContext.OzonTokens.AsNoTracking().OrderBy(token => token.id).ToListAsync(cancellationToken);
            List<WbTokensModel> wbTokens = await configurableContext.WbTokens.AsNoTracking().OrderBy(token => token.id).ToListAsync(cancellationToken);
            await StocksOzon(WithUniqueNames(ozonTokens, token => token.Name, "Ozon", failedStores), failedStores, cancellationToken);
            await StocksWb(WithUniqueNames(wbTokens, token => token.Name, "Wildberries", failedStores), failedStores, cancellationToken);

            if (failedStores.Count == 0)
            {
                _logger.LogInformation("Run finished: stocks collected for every store");
                return RunResult.Succeeded;
            }

            _logger.LogError("Run finished with failures: stocks failed for {FailedStores}", string.Join(", ", failedStores));
            return RunResult.CommandsFailed;
        }

        // The name is the store_id of every row, so two stores with one name would replace each other's day.
        private List<T> WithUniqueNames<T>(List<T> tokens, Func<T, string> name, string marketplace, List<string> failedStores)
        {
            HashSet<string> repeated = tokens.GroupBy(name).Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet();
            foreach (string store in repeated)
            {
                failedStores.Add($"{marketplace} {store}");
                _logger.LogError("Stocks skipped for {Marketplace} store {Store}: more than one token has this name", marketplace, store);
            }

            return tokens.Where(token => !repeated.Contains(name(token))).ToList();
        }

        private async Task StocksOzon(IEnumerable<OzonTokensModel> ozonTokensModel, List<string> failedStores, CancellationToken cancellationToken)
        {
            foreach (OzonTokensModel token in ozonTokensModel)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    AdditionalInfo additionalInfo = new AdditionalInfo(token.Name, token.GroupName, _timeProvider);
                    OzonApiClient apiClient = _ozonApiClientFactory.Create(token);

                    List<ConfigurableStockItemModel> items = await OffsetPaging.ReadAll(
                        offset => apiClient.GetStocks<ConfigurableStockItemModel>(offset, cancellationToken),
                        OzonApiClient.PageSize, "Ozon v2/analytics/stock_on_warehouses", cancellationToken);
                    additionalInfo.AddAdditionalInfo(items);
                    additionalInfo.AddAdditionalGroupInfo(items);
                    await configurableContext.ReplaceDayAsync(items, row => new { row.sku, row.warehouse_name }, cancellationToken);
                }
                catch (Exception e) when (!cancellationToken.IsCancellationRequested)
                {
                    failedStores.Add($"Ozon {token.Name}");
                    _logger.LogError(e, "Stocks failed for Ozon store {Store}", token.Name);
                }
                finally
                {
                    // A failed save leaves its rows tracked as added; the next store's save would insert them again.
                    configurableContext.ChangeTracker.Clear();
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
                    AdditionalInfo additionalInfo = new AdditionalInfo(token.Name, token.GroupName, _timeProvider);
                    WbApiClient apiClient = _wbcApiClientFactory.Create(token);
                    // wb_stocks in the configuration database has no store_group column, unlike ozon_stocks.
                    List<MarketplaceAnalytics.WB.Stocks.StockModel> res = await apiClient.GetStocks(_runStart.Utc, 1, cancellationToken);
                    additionalInfo.AddAdditionalInfo(res);
                    await configurableContext.ReplaceDayAsync(res, row => new { row.barcode, row.warehouseName }, cancellationToken);
                }
                catch (Exception e) when (!cancellationToken.IsCancellationRequested)
                {
                    failedStores.Add($"Wildberries {token.Name}");
                    _logger.LogError(e, "Stocks failed for Wildberries store {Store}", token.Name);
                }
                finally
                {
                    configurableContext.ChangeTracker.Clear();
                }
            }
        }
    }
}

