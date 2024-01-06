using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.Orders
{
    public class OrderCommand : ICommand
    {
        private WbContext _context;
        private WbApiClient _apiClient;

        public OrderCommand(WbContext context, WbApiClient apiClient)
        {
            _context = context;
            _apiClient = apiClient;
        }

        public async Task Execute()
        {
            List<OrderModel> res = await _apiClient.GetOrders(1);
            if (res.Count == 0) return;
            foreach (var item in res)
            {
               item.update_time = DateTime.UtcNow;
            }

            await _context.WbOrders.AddRangeAsync(res);
            await _context.SaveChangesAsync();
        }
        public string GetGroup() => "WbOrder";
    }
}
