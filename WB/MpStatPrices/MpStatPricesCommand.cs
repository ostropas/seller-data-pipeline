using MarketplaceAnalytics.ApiClients.Wb;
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

        public MpStatPricesCommand(WbContext context, WbMPStatApiClient client)
        {
            _context = context;
            _client = client;
        }

        public async Task Execute()
        {
            List<Task<List<MpStatPricesModel>>> tasks = new List<Task<List<MpStatPricesModel>>>
            {
                _client.GetPrices("<seller-1>", 1),
                _client.GetPrices("<seller-2>", 1)
            };

            await Task.WhenAll(tasks);

            foreach (Task<List<MpStatPricesModel>> item in tasks)
            {
                if (item.Result.Count == 0) continue;

                foreach (MpStatPricesModel price in item.Result)
                {
                    price.update_time = DateTime.UtcNow;
                }

                await _context.WbMpStatPrices.AddRangeAsync(item.Result);
                await _context.SaveChangesAsync();
            }
        }

        public string GetGroup() => "WbPrices";
    }
}
