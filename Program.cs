using MarketplaceAnalytics;
using MarketplaceAnalytics.WB;
using MarketplaceAnalytics.Ozon;
using Newtonsoft.Json;

using System;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Infrastructure;

class Program
{
    static public async Task Main(String[] args)
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        LogWriter logWriter = new LogWriter();

        logWriter.Log("Start update");

        RequestHelper.Init(logWriter);

        try
        {
            string strSettings = File.ReadAllText(args[0]);
            Settings settings = JsonConvert.DeserializeObject<Settings>(strSettings);

            List<IBaseExecutor> executors = new()
            {
                new WBRequestsExecutor(settings.WbSettings, logWriter),
                new OzonRequestsExecutor(settings.OzonSettings, logWriter)
            };


            List<Task> tasks = executors.Select(c => Task.Run(c.Execute)).ToList();
            await Task.WhenAll(tasks);
        }
        catch (Exception e)
        {
            logWriter.Log($"Update error: {e.ToString()}");
            return;
        }

        logWriter.Log("Update completed");
    }
}

