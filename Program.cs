using MarketplaceAnalytics;
using MarketplaceAnalytics.WB;
using MarketplaceAnalytics.Ozon;
using Newtonsoft.Json;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore;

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
    }

    public class OzonContextFactory : IDesignTimeDbContextFactory<OzonContext>
    {
        public OzonContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<OzonContext>();
            optionsBuilder.UseNpgsql().UseSnakeCaseNamingConvention();

            return new OzonContext(optionsBuilder.Options);
        }
    }
}

