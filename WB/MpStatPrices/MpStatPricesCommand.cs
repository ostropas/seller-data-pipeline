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

        public MpStatPricesCommand(WbContext context, WbMPStatApiClient client, IAdditionalInfo additionalInfo,
            IOptions<MpStatsOptions> options, ILogger<MpStatPricesCommand> logger)
        {
            _context = context;
            _client = client;
            _additionalInfo = additionalInfo;
            _options = options.Value;
            _logger = logger;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<string> sellers = _options.Sellers
                .Where(seller => !string.IsNullOrWhiteSpace(seller))
                .ToList();

            if (sellers.Count == 0)
            {
                _logger.LogWarning("WbSettings:MpStatSellers is empty; skipping MPStats prices");
                return;
            }

            List<Task<List<MpStatPricesModel>>> tasks = sellers
                .Select(seller => _client.GetPrices(seller, 1))
                .ToList();

            await Task.WhenAll(tasks);

            foreach (Task<List<MpStatPricesModel>> item in tasks)
            {
                if (item.Result.Count == 0) continue;

                _additionalInfo.AddAdditionalInfo(item.Result);
                await _context.WbMpStatPrices.AddRangeAsync(item.Result, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        public string GetGroup() => "WbPrices";
    }
}
