using MarketplaceAnalytics.Ozon;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using MarketplaceAnalytics.WB;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics;
using MarketplaceAnalytics.Ozon.Stocks;

class Program
{
    static public async Task Main(String[] args)
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

        IServiceCollection services = new ServiceCollection();

        Startup startup = new Startup(args[0]);
        startup.ConfigureServices(services);
        IServiceProvider serviceProvider = services.BuildServiceProvider();

        var service = serviceProvider.GetService<CommandsExecutor>();
        await service.ExecuteCommands();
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

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddLogging(opt => opt.AddConsole());
            services.AddSingleton(Configuration);

            services.AddDbContext<OzonContext>(opt =>
            {
                opt.UseNpgsql(Configuration["OzonSettings:ConnectionString"]).UseSnakeCaseNamingConvention();
            });
            services.AddDbContext<WbContext>(opt =>
            {
                opt.UseNpgsql(Configuration["WbSettings:ConnectionString"]).UseSnakeCaseNamingConvention();
            });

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
            });
            services.AddSingleton<OzonApiClient>();

            services.AddHttpClient<OzonApiClient>(httpClient =>
            {
                httpClient.DefaultRequestHeaders.Add("Client-Id", Configuration["OzonSettings:ClientId"]);
                httpClient.DefaultRequestHeaders.Add("Api-Key", Configuration["OzonSettings:ApiKey"]);
                httpClient.BaseAddress = new Uri("https://api-seller.ozon.ru/");
            });


            services.AddSingleton<CommandsExecutor>();

            services.AddTransient<ICommand, StockCommand>();
        }
    }

    public interface IMyService
    {
        Task MyServiceMethod();
    }

    public interface SecondService
    {
        void Lol();
    }

    public class LolClass : SecondService
    {
        private readonly ILogger<LolClass> _logger;

        public LolClass(ILogger<LolClass> logger)
        {
            _logger = logger;
        }

        public void Lol()
        {
            _logger.LogInformation("Prekol");
        }
    }

    public class MyService : IMyService
    {
        private readonly string _baseUrl;
        private readonly string _token;
        private readonly ILogger<MyService> _logger;

        public MyService(ILoggerFactory loggerFactory, IConfigurationRoot config, OzonContext ozonContext, WbContext wbContext)
        {
            //var baseUrl = config["SomeConfigItem:BaseUrl"];
            //var token = config["SomeConfigItem:Token"];

            //_baseUrl = baseUrl;
            //_token = token;
            _logger = loggerFactory.CreateLogger<MyService>();
        }

        public async Task MyServiceMethod()
        {
            _logger.LogInformation("lol");
            _logger.LogInformation("kek");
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

    // Customized ILoggerProvider, writes logs to text files
    public class CustomFileLoggerProvider : ILoggerProvider
    {
        private readonly StreamWriter _logFileWriter;

        public CustomFileLoggerProvider()
        {
            string logPath = $"log_{DateTime.Now.Date.ToString("yyyy_MM_dd_hh_mm")}.txt";
            _logFileWriter = new StreamWriter(logPath, append: true);
        }

        public ILogger CreateLogger(string categoryName)
        {
            return new CustomFileLogger(categoryName, _logFileWriter);
        }

        public void Dispose()
        {
            _logFileWriter.Dispose();
        }
    }

    // Customized ILogger, writes logs to text files
    public class CustomFileLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly StreamWriter _logFileWriter;

        public CustomFileLogger(string categoryName, StreamWriter logFileWriter)
        {
            _categoryName = categoryName;
            _logFileWriter = logFileWriter;
        }

        public IDisposable BeginScope<TState>(TState state)
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            // Ensure that only information level and higher logs are recorded
            return logLevel >= LogLevel.Information;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception exception,
            Func<TState, Exception, string> formatter)
        {
            // Ensure that only information level and higher logs are recorded
            if (!IsEnabled(logLevel))
            {
                return;
            }

            // Get the formatted log message
            var message = formatter(state, exception);

            //Write log messages to text file
            _logFileWriter.WriteLine($"[{logLevel}] [{_categoryName}] {message}");
            _logFileWriter.Flush();
        }
    }

    public class CommandsExecutor
    {
        private readonly IEnumerable<ICommand> _commands;
        private readonly ILogger _logger;
        public CommandsExecutor(ILogger<CommandsExecutor> logger, IEnumerable<ICommand> commands)
        {
            _logger = logger;
            _commands = commands;
        }

        public async Task ExecuteCommands()
        {
            _logger.LogInformation("Start execute");
            List<Task> tasks = _commands.Select(c => Task.Run(c.Execute)).ToList();
            await Task.WhenAll(tasks);
            _logger.LogInformation("Complete execute");
        }
    }
}

