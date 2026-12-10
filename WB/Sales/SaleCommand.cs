using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.Sales
{
    public class SaleCommand : ICommand
    {
        private WbContext _context;
        private WbApiClient _apiClient;
        private IAdditionalInfo _additionalInfo;

        public SaleCommand (WbContext context, WbApiClient apiClient, IAdditionalInfo additionalInfo)
        {
            _context = context;
            _apiClient = apiClient;
            _additionalInfo = additionalInfo;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<SaleModel> res = await _apiClient.GetSales(60, cancellationToken);
            _additionalInfo.AddAdditionalInfo(res);
            await _context.UpsertAsync(res, row => new { row.store_id, row.saleID }, cancellationToken);
        }

        public string GetGroup() => "WbSale";
    }
}
