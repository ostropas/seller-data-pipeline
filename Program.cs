using MarketplaceAnalytics;
using MarketplaceAnalytics.WB;
using Newtonsoft.Json;
using System.Text.Json.Nodes;

string strSettings = File.ReadAllText("settings.json");
Settings settings = JsonConvert.DeserializeObject<Settings>(strSettings);

List<IBaseExecutor> executors = new()
{
    new WBRequestsExecutor(settings.WbSettings.AuthKey)
};

foreach (IBaseExecutor item in executors)
{
    await item.Execute(); 
}
