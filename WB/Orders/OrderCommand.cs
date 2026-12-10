using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.Orders
{
    public class OrderCommand : ICommand
    {
        private WbContext _context;
        private WbApiClient _apiClient;
        private IAdditionalInfo _additionalInfo;

        public OrderCommand(WbContext context, WbApiClient apiClient, IAdditionalInfo additionalInfo)
        {
            _context = context;
            _apiClient = apiClient;
            _additionalInfo = additionalInfo;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<OrderModel> res = await _apiClient.GetOrders(60, cancellationToken);
            if (res.Count == 0) return;


            List<OrderModel> toAdd = new();
            List<OrderModel> toRemove = new();
            Dictionary<string, OrderModel> dict = _context.WbOrders.Where(x => !string.IsNullOrEmpty(x.srid))
                .ToList().DistinctBy(x => x.srid).ToDictionary(x => x.srid!, x => x);


            foreach (OrderModel item in res)
            {
                if (!string.IsNullOrEmpty(item.srid))
                {
                    if (dict.TryGetValue(item.srid, out OrderModel? model))
                    {
                        toRemove.Add(model);
                    }
                }
                toAdd.Add(item);
            }

            _context.WbOrders.RemoveRange(toRemove);
            _additionalInfo.AddAdditionalInfo(toAdd);
            await _context.WbOrders.AddRangeAsync(toAdd, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
        public string GetGroup() => "WbOrder";
    }
}
