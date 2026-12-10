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

        internal const int MaxPages = 200;

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<CardModel> cards = new List<CardModel>();
            for (int page = 1; ; page++)
            {
                if (page > MaxPages)
                {
                    throw new InvalidOperationException($"Wildberries api/v2/nm-report/detail has more than {MaxPages} pages");
                }

                cancellationToken.ThrowIfCancellationRequested();
                Data res = await _client.GetNmReport(1, page, cancellationToken);
                cards.AddRange(res.cards);
                if (!res.isNextPage) break;
            }

            if (cards.Count == 0) return;

            _additionalInfo.AddAdditionalInfo(cards);
            await _context.WbNmCards.AddRangeAsync(cards, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public string GetGroup() => "WbNmReport";
    }
}
