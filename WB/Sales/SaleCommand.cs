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
            List<SaleModel> res = await _apiClient.GetSales(14);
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
                item.update_time = DateTime.UtcNow;
                toAdd.Add(item);
            }

            _context.WbSales.RemoveRange(toRemove);
            await _context.WbSales.AddRangeAsync(toAdd);
            await _context.SaveChangesAsync();
        }

        public string GetGroup() => "WbSale";
    }
}
