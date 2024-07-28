using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.NmReport
{
    internal class NmCommand : ICommand
    {
        private readonly WbContext _context;
        private readonly WbSuppliersApiClient _client;
        private readonly IAdditionalInfo _additionalInfo;

        public NmCommand(WbContext context, WbSuppliersApiClient client, IAdditionalInfo additionalInfo)
        {
            _context = context;
            _client = client;
            _additionalInfo = additionalInfo;
        }

        public async Task Execute()
        {
            int page = 1;
            int maxIterations = 200;
            List<CardModel> cards = new List<CardModel>();
            while (true && maxIterations-- > 0)
            {
                Data? res = await _client.GetNmReport(1, page);
                if (res == null)
                {
                    break;
                }
                cards.AddRange(res.cards);
                if (!res.isNextPage) break;
                page++;
            }

            if (cards.Count == 0) return;

            _additionalInfo.AddAdditionalInfo(cards);
            await _context.WbNmCards.AddRangeAsync(cards);
            await _context.SaveChangesAsync();
        }

        public string GetGroup() => "WbNmReport";
    }
}
