using MarketplaceAnalytics.Ozon;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using MarketplaceAnalytics.WB;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Analytics;
using MarketplaceAnalytics.Ozon.Orders;
using System.Reflection;
using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Ozon.Postings;
using MarketplaceAnalytics.WB.ReportDetail;
using MarketplaceAnalytics.WB.MpStatPrices;
using MarketplaceAnalytics.Ozon.Stocks;
using MarketplaceAnalytics.WB.NmReport;
using MarketplaceAnalytics.Configurable;

partial class Program
{
    static public async Task Main(String[] args)
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

        Console.WriteLine("Args:");
        foreach (string item in args)
        {
            Console.WriteLine(item);
        }

        IServiceCollection services = new ServiceCollection();

        Startup startup = new Startup(args[0]);
        List<string> filter = new List<string>();
        if (args.Length > 1)
        {
            filter = args[1].Split(';').ToList();
        }
        startup.ConfigureServices(services);
        IServiceProvider serviceProvider = services.BuildServiceProvider();

        var service = serviceProvider.GetRequiredService<ICommandsExecutor>();
        await service.ExecuteCommands(filter);
    }

    public class Startup
    {
        IConfigurationRoot Configuration { get; }

        public Startup(string configName)
        {
            var builder = new ConfigurationBuilder()
                .AddJsonFile(configName);

            Configuration = builder.Build();
        }

        private bool AdvertExist()
        {
            string? advertApiKey = Configuration["WbSettings:AdvertApiKey"];
            return advertApiKey != null;
        }

        private bool MpStatExist()
        {
            string? mpStat = Configuration["WbSettings:MpStatApiKey"];
            return mpStat != null;
        }

        private List<string> ReadMpStatSellers()
        {
            return Configuration.GetSection("WbSettings:MpStatSellers").GetChildren()
                .Select(seller => seller.Value)
                .OfType<string>()
                .Where(seller => !string.IsNullOrWhiteSpace(seller))
                .ToList();
        }

        private bool SuppliersExist()
        {
            string? val = Configuration["WbSettings:SuppliersApiKey"];
            return val != null;
        }

        private bool OzonExist()
        {
            string? val = Configuration["OzonSettings:ApiKey"];
            return val != null;
        }

        private bool WbExist()
        {
            string? val = Configuration["WbSettings:AuthKey"];
            return val != null;
        }

        private bool Configurable()
        {
            string? val = Configuration["Configurable:ConnectionString"];
            return val != null;
        }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddLogging(opt => opt.AddConsole());
            services.AddSingleton(Configuration);
            services.AddTransient<IAdditionalInfo, AdditionalInfo>(provider => new AdditionalInfo(Configuration["StoreId"], ""));


            if (Configurable())
            {
                services.AddSingleton<ICommandsExecutor, ConfigurableExecutor>();
                services.AddSingleton<WbApiClient.WbApiClientFactory>();
                services.AddSingleton<OzonApiClient.OzonApiClientFactory>();

            services.AddDbContext<ConfigurableContext>(opt =>
            {
                opt.UseNpgsql(Configuration["Configurable:ConnectionString"]).UseSnakeCaseNamingConvention();
            }, contextLifetime: ServiceLifetime.Transient);
                return;
            }

            services.AddDbContext<OzonContext>(opt =>
            {
#if DEBUG
                opt.UseInMemoryDatabase("OzonDb");
#else
                opt.UseNpgsql(Configuration["OzonSettings:ConnectionString"]).UseSnakeCaseNamingConvention();
#endif
            }, contextLifetime: ServiceLifetime.Transient);
            services.AddDbContext<WbContext>(opt =>
            {
#if DEBUG
                opt.UseInMemoryDatabase("WbDb");
#else
                opt.UseNpgsql(Configuration["WbSettings:ConnectionString"]).UseSnakeCaseNamingConvention();
#endif
            }, contextLifetime: ServiceLifetime.Transient);

            services.AddLogging(b =>
            {
                b.AddSimpleConsole(options =>
                {
                    options.IncludeScopes = true;
                    options.SingleLine = true;
                    options.TimestampFormat = "HH:mm:ss ";
                });

                b.SetMinimumLevel(LogLevel.Information);
                b.AddProvider(new CustomFileLoggerProvider());
                b.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);
            });

            services.AddSingleton<WbApiClient>();
            services.AddHttpClient<WbApiClient>(httpClient =>
            {

                httpClient.DefaultRequestHeaders.Add("Authorization", Configuration["WbSettings:AuthKey"]);
                httpClient.BaseAddress = new Uri("https://statistics-api.wildberries.ru/");
            });

            if (SuppliersExist())
            {
                services.AddSingleton<WbSuppliersApiClient>();
                services.AddHttpClient<WbSuppliersApiClient>(httpClient =>
                {

                    httpClient.DefaultRequestHeaders.Add("Authorization", Configuration["WbSettings:SuppliersApiKey"]);
                    httpClient.BaseAddress = new Uri("https://seller-analytics-api.wildberries.ru/");
                });
            }

            if (AdvertExist())
            {
                services.AddSingleton<WbAdvertApiClient>();
                services.AddHttpClient<WbAdvertApiClient>(httpClient =>
                {
                    httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {Configuration["WbSettings:AdvertApiKey"]}");
                    httpClient.BaseAddress = new Uri("https://advert-media-api.wb.ru/");
                });
            }

            if (MpStatExist())
            {
                services.AddSingleton<WbMPStatApiClient>();
                services.AddHttpClient<WbMPStatApiClient>(httpClient =>
                {
                    httpClient.DefaultRequestHeaders.Add("X-Mpstats-TOKEN", Configuration["WbSettings:MpStatApiKey"]);
                    httpClient.BaseAddress = new Uri("https://mpstats.io/");
                });
            }


            services.AddSingleton<ICommandsExecutor, CommandsExecutor>();

            // Ozon
            if (OzonExist())
            {
                services.AddSingleton<OzonApiClient>();
                services.AddHttpClient<OzonApiClient>(httpClient =>
                {
                    httpClient.DefaultRequestHeaders.Add("Client-Id", Configuration["OzonSettings:ClientId"]);
                    httpClient.DefaultRequestHeaders.Add("Api-Key", Configuration["OzonSettings:ApiKey"]);
                    httpClient.BaseAddress = new Uri("https://api-seller.ozon.ru/");
                });
                services.AddTransient<ICommand, StockCommand>();
                services.AddTransient<ICommand, DeliveryCommand>();
                services.AddTransient<ICommand, DailyDeliveryCommand>();
                services.AddTransient<ICommand, AnalyticsCommand>();
                services.AddTransient<ICommand, OrderCommand>();
                services.AddTransient<ICommand, PostingCommand>();
            }

            if (WbExist())
            {
                // WB
                services.AddTransient<ICommand, ReportDetailCommand>();
                services.AddTransient<ICommand, MarketplaceAnalytics.WB.Stocks.StockCommand>();
                services.AddTransient<ICommand, MarketplaceAnalytics.WB.Sales.SaleCommand>();
                services.AddTransient<ICommand, MarketplaceAnalytics.WB.Orders.OrderCommand>();

                if (AdvertExist())
                {
                    services.AddTransient<ICommand, MarketplaceAnalytics.WB.Campaigns.CampaignCommand>();
                }

                if (MpStatExist())
                {
                    services.AddSingleton(new MpStatSettings(ReadMpStatSellers()));
                    services.AddTransient<ICommand, MpStatPricesCommand>();
                }

                if (SuppliersExist())
                {
                    services.AddTransient<ICommand, NmCommand>();
                }
            }
        }
    }

    public interface ICommandsExecutor
    {
        Task ExecuteCommands(List<string> filter);
    }

    public class CommandsExecutor : ICommandsExecutor
    {
        private readonly IEnumerable<ICommand> _commands;
        private readonly ILogger _logger;
        public CommandsExecutor(ILogger<CommandsExecutor> logger, IEnumerable<ICommand> commands)
        {
            _logger = logger;
            _commands = commands;
        }

        public async Task ExecuteCommands(List<string> filter)
        {
            _logger.LogInformation("Start execute");

            IEnumerable<ICommand> filteredCommands = _commands;
            if (filter.Count > 0)
            {
                filteredCommands = filteredCommands.Where(x => filter.Contains(x.GetGroup())).ToList();
            }

            IEnumerable<IGrouping<string, ICommand>> groups = filteredCommands.GroupBy(c => c.GetGroup());

            List<Task> tasks = new List<Task>();

            foreach (IGrouping<string, ICommand> group in groups)
            {
                List<ICommand> commands = group.ToList();

                tasks.Add(Task.Run(async () =>
                {
                    foreach (ICommand command in commands)
                    {
                        _logger.LogInformation($"{command.GetType()} start");
                        await command.Execute();
                        _logger.LogInformation($"{command.GetType()} completed");
                    }
                }));
            }

            await Task.WhenAll(tasks);
            _logger.LogInformation("Complete execute");
        }
    }
}

