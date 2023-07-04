using MarketplaceAnalytics;
using MarketplaceAnalytics.WB;

List<IBaseExecutor> executors = new()
{
    new WBRequestsExecutor()
};

foreach (IBaseExecutor item in executors)
{
    await item.Execute(); 
}
