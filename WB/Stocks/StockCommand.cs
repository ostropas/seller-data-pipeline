
using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.Stocks
{
    internal class StockCommand : ICommand
    {
        private WbContext _context;
        private WbApiClient _apiClient;
        private IAdditionalInfo _additionalInfo;

        public StockCommand(WbContext context, WbApiClient apiClient, IAdditionalInfo additionalInfo)
        {
            _context = context;
            _apiClient = apiClient;
            _additionalInfo = additionalInfo;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<StockModel> res = await _apiClient.GetStocks(1, cancellationToken);
            if (res.Count == 0) return;

            _additionalInfo.AddAdditionalInfo(res);
            await _context.WbStocks.AddRangeAsync(res, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public string GetGroup() => "WbStock";
    }
}
