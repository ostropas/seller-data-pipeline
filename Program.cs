using MarketplaceAnalytics;
using MarketplaceAnalytics.WB;
using MarketplaceAnalytics.Ozon;
using Newtonsoft.Json;

using System;

class Program
{
    static public async Task Main(String[] args)
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

        string strSettings = File.ReadAllText(args[0]);
        Settings settings = JsonConvert.DeserializeObject<Settings>(strSettings);

        List<IBaseExecutor> executors = new()
        {
            new WBRequestsExecutor(settings.WbSettings),
            new OzonRequestsExecutor(settings.OzonSettings)
        };

        foreach (IBaseExecutor item in executors)
        {
            await item.Execute(); 
        }

        Console.WriteLine("Update completed");
    }
}

