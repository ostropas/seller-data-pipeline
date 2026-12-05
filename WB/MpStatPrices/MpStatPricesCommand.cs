using MarketplaceAnalytics.ApiClients.Wb;
using Microsoft.Extensions.Logging;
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
        private readonly MpStatSettings _settings;
        private readonly ILogger<MpStatPricesCommand> _logger;

        public MpStatPricesCommand(WbContext context, WbMPStatApiClient client, IAdditionalInfo additionalInfo,
            MpStatSettings settings, ILogger<MpStatPricesCommand> logger)
        {
            _context = context;
            _client = client;
            _additionalInfo = additionalInfo;
            _settings = settings;
            _logger = logger;
        }

        public async Task Execute()
        {
            if (_settings.Sellers.Count == 0)
            {
                _logger.LogWarning("WbSettings:MpStatSellers is empty; skipping MPStats prices");
                return;
            }

            List<Task<List<MpStatPricesModel>>> tasks = _settings.Sellers
                .Select(seller => _client.GetPrices(seller, 1))
                .ToList();

            await Task.WhenAll(tasks);

            foreach (Task<List<MpStatPricesModel>> item in tasks)
            {
                if (item.Result.Count == 0) continue;

                _additionalInfo.AddAdditionalInfo(item.Result);
                await _context.WbMpStatPrices.AddRangeAsync(item.Result);
                await _context.SaveChangesAsync();
            }
        }

        public string GetGroup() => "WbPrices";
    }
}
