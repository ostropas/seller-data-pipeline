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
            List<OrderModel> res = await _apiClient.GetOrders(60);
            if (res.Count == 0) return;


            List<OrderModel> toAdd = new();
            List<OrderModel> toRemove = new();
            Dictionary<string, OrderModel> dict = _context.WbOrders.Where(x => !string.IsNullOrEmpty(x.srid))
                .ToList().DistinctBy(x => x.srid).ToDictionary(x => x.srid, x => x);


            foreach (OrderModel item in res)
            {
                if (!string.IsNullOrEmpty(item.srid))
                {
                    if (dict.TryGetValue(item.srid, out OrderModel? model))
                    {
                        toRemove.Add(model);
                    }
                }
                item.update_time = DateTime.UtcNow;
                toAdd.Add(item);
            }

            _context.WbOrders.RemoveRange(toRemove);
            await _context.WbOrders.AddRangeAsync(toAdd);
            await _context.SaveChangesAsync();
        }
        public string GetGroup() => "WbOrder";
    }
}
