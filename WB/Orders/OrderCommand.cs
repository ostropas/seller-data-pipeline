using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.Orders
{
    internal class OrderCommand : ICommand
    {
        private WbContext _context;
        private WbApiClient _apiClient;
        private IAdditionalInfo _additionalInfo;
        private readonly RunStart _runStart;

        public OrderCommand(WbContext context, WbApiClient apiClient, IAdditionalInfo additionalInfo, RunStart runStart)
        {
            _context = context;
            _apiClient = apiClient;
            _additionalInfo = additionalInfo;
            _runStart = runStart;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<OrderModel> res = await _apiClient.GetOrders(_runStart.Utc, 60, cancellationToken);
            _additionalInfo.AddAdditionalInfo(res);
            foreach (OrderModel order in res.Where(order => order.srid == ""))
            {
                order.srid = null;
            }

            await _context.UpsertAsync(res, row => new { row.store_id, row.srid }, cancellationToken);
        }

        public string GetGroup() => "WbOrder";
    }
}
