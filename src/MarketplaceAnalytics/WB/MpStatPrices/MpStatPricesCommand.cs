using MarketplaceAnalytics.ApiClients.Wb;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB.MpStatPrices
{
    internal class MpStatPricesCommand : ICommand
    {
        private readonly WbContext _context;
        private readonly WbMPStatApiClient _client;
        private readonly IAdditionalInfo _additionalInfo;
        private readonly MpStatsOptions _options;
        private readonly ILogger<MpStatPricesCommand> _logger;
        private readonly RunStart _runStart;

        public MpStatPricesCommand(WbContext context, WbMPStatApiClient client, IAdditionalInfo additionalInfo,
            IOptions<MpStatsOptions> options, ILogger<MpStatPricesCommand> logger, RunStart runStart)
        {
            _context = context;
            _client = client;
            _additionalInfo = additionalInfo;
            _options = options.Value;
            _logger = logger;
            _runStart = runStart;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<string> sellers = _options.Sellers
                .Where(seller => !string.IsNullOrWhiteSpace(seller))
                .Distinct()
                .ToList();

            if (sellers.Count == 0)
            {
                _logger.LogWarning("WbSettings:MpStatSellers is empty; skipping MPStats prices");
                return;
            }

            (List<MpStatPricesModel> prices, AggregateException? failure) = await ReadPrices(_client, sellers, _runStart.Utc, cancellationToken);

            _additionalInfo.AddAdditionalInfo(prices);
            await _context.UpsertAsync(prices, row => new { row.store_id, row.seller, row.id, row.snapshot_date }, cancellationToken);

            if (failure is not null)
            {
                throw failure;
            }
        }

        // One seller that fails must not cost the prices of the others: the command saves what arrived, then fails with the rest.
        internal static async Task<(List<MpStatPricesModel> Prices, AggregateException? Failure)> ReadPrices(
            WbMPStatApiClient client, IReadOnlyCollection<string> sellers, DateTime now, CancellationToken cancellationToken)
        {
            Dictionary<string, Task<List<MpStatPricesModel>>> requests = sellers.ToDictionary(seller => seller, seller => client.GetPrices(seller, now, 1, cancellationToken));

            Task allRequests = Task.WhenAll(requests.Values);
            await allRequests.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            cancellationToken.ThrowIfCancellationRequested();

            List<MpStatPricesModel> prices = requests.Values
                .Where(request => request.IsCompletedSuccessfully)
                .SelectMany(request => request.Result)
                .ToList();

            List<KeyValuePair<string, Task<List<MpStatPricesModel>>>> failed = requests.Where(request => !request.Value.IsCompletedSuccessfully).ToList();
            AggregateException? failure = failed.Count == 0
                ? null
                : new AggregateException(
                    $"MPStats prices failed for {failed.Count} of {sellers.Count} sellers: {string.Join(", ", failed.Select(request => request.Key))}",
                    failed.Select(request => request.Value.Exception?.InnerException ?? new TaskCanceledException(request.Value)));
            return (prices, failure);
        }

        public string GetGroup() => "WbPrices";
    }
}
