using MarketplaceAnalytics;
using MarketplaceAnalytics.WB;
using Newtonsoft.Json;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

string strSettings = File.ReadAllText("settings.json");
Settings settings = JsonConvert.DeserializeObject<Settings>(strSettings);

List<IBaseExecutor> executors = new()
{
    new WBRequestsExecutor(settings.WbSettings)
};

foreach (IBaseExecutor item in executors)
{
    await item.Execute(); 
}
