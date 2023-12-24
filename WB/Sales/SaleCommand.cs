using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.Sales
{
    public class SaleCommand : ICommand
    {
        private WbContext _context;
        private WbApiClient _apiClient;

        public SaleCommand (WbContext context, WbApiClient apiClient)
        {
            _context = context;
            _apiClient = apiClient;
        }

        public async Task Execute()
        {
            List<SaleModel> res = await _apiClient.GetSales(1);
            if (res.Count == 0) return;

            await _context.WbSales.AddRangeAsync(res);
            await _context.SaveChangesAsync();
        }

        public string GetGroup() => "WbSale";
    }
}
