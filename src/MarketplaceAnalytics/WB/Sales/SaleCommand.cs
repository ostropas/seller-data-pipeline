using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.Sales
{
    internal class SaleCommand : ICommand
    {
        private WbContext _context;
        private WbApiClient _apiClient;
        private IAdditionalInfo _additionalInfo;
        private readonly RunStart _runStart;

        public SaleCommand (WbContext context, WbApiClient apiClient, IAdditionalInfo additionalInfo, RunStart runStart)
        {
            _context = context;
            _apiClient = apiClient;
            _additionalInfo = additionalInfo;
            _runStart = runStart;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<SaleModel> res = await _apiClient.GetSales(_runStart.Utc, 60, cancellationToken);
            _additionalInfo.AddAdditionalInfo(res);
            await _context.UpsertAsync(res, row => new { row.store_id, row.saleID }, cancellationToken);
        }

        public string GetGroup() => "WbSale";
    }
}
