using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.NmReport
{
    internal class NmCommand : ICommand
    {
        private readonly WbContext _context;
        private readonly WbSuppliersApiClient _client;
        private readonly IAdditionalInfo _additionalInfo;
        private readonly RunStart _runStart;

        public NmCommand(WbContext context, WbSuppliersApiClient client, IAdditionalInfo additionalInfo, RunStart runStart)
        {
            _context = context;
            _client = client;
            _additionalInfo = additionalInfo;
            _runStart = runStart;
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
                Data res = await _client.GetNmReport(_runStart.Utc, 1, page, cancellationToken);
                cards.AddRange(res.cards);
                if (!res.isNextPage) break;
            }

            if (cards.Count == 0) return;

            _additionalInfo.AddAdditionalInfo(cards);
            cards = _context.LastPerKey(cards, card => card.nmID);
            string store = cards[0].store_id;
            DateOnly day = cards[0].snapshot_date;
            List<int> nmIds = cards.Select(card => card.nmID).ToList();
            await _context.ReplaceAsync(
                _context.WbNmCards.Where(card => card.store_id == store && card.snapshot_date == day && nmIds.Contains(card.nmID)),
                cards, cancellationToken);
        }

        public string GetGroup() => "WbNmReport";
    }
}
