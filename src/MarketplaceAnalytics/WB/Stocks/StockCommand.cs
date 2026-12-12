
using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.Stocks
{
    internal class StockCommand : ICommand
    {
        private WbContext _context;
        private WbApiClient _apiClient;
        private IAdditionalInfo _additionalInfo;
        private readonly RunStart _runStart;

        public StockCommand(WbContext context, WbApiClient apiClient, IAdditionalInfo additionalInfo, RunStart runStart)
        {
            _context = context;
            _apiClient = apiClient;
            _additionalInfo = additionalInfo;
            _runStart = runStart;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<StockModel> res = await _apiClient.GetStocks(_runStart.Utc, 1, cancellationToken);
            if (res.Count == 0) return;

            _additionalInfo.AddAdditionalInfo(res);
            await _context.ReplaceDayAsync(res, row => new { row.barcode, row.warehouseName }, cancellationToken);
        }

        public string GetGroup() => "WbStock";
    }
}
