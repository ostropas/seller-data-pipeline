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
            res = res.DistinctBy(x => x.srid).ToList();
            if (res.Count == 0) return;

            List<SaleModel> toAdd = new();
            List<SaleModel> toRemove = new();
            Dictionary<string, SaleModel> dict = _context.WbSales.Where(x => !string.IsNullOrEmpty(x.srid))
                .ToList().DistinctBy(x => x.srid).ToDictionary(x => x.srid, x => x);
            foreach (SaleModel item in res)
            {
                if (dict.TryGetValue(item.srid, out SaleModel? model))
                {
                    toRemove.Add(model);
                }
                toAdd.Add(item);
            }

            _context.WbSales.RemoveRange(toRemove);
            _additionalInfo.AddAdditionalInfo(toAdd);
            await _context.WbSales.AddRangeAsync(toAdd, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public string GetGroup() => "WbSale";
    }
}
