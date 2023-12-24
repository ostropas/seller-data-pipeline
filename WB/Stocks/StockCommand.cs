
using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.Stocks
{
    internal class StockCommand : ICommand
    {
        private WbContext _context;
        private WbApiClient _apiClient;

        public StockCommand(WbContext context, WbApiClient apiClient)
        {
            _context = context;
            _apiClient = apiClient;
        }

        public async Task Execute()
        {
            List<StockModel> res = await _apiClient.GetStocks(1);
            if (res.Count == 0) return;

            foreach (StockModel stock in res)
            {
                stock.update_time = DateTime.Now;
            }

            await _context.WbStocks.AddRangeAsync(res);
            await _context.SaveChangesAsync();
        }

        public string GetGroup() => "WbStock";
    }
}
