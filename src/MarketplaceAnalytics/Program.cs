using MarketplaceAnalytics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

partial class Program
{
    internal const int ExitSucceeded = 0;
    internal const int ExitFailed = 1;
    internal const int ExitUsageError = 2;
    internal const int ExitCancelled = 130;

    // Shorter than the 10 seconds docker stop waits before SIGKILL, so a stopped container still exits with 130.
    private static readonly TimeSpan StopGracePeriod = TimeSpan.FromSeconds(5);

    public static async Task<int> Main(string[] args)
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

        CommandLineOptions commandLine;
        string configPath;
        IHost host;
        try
        {
            commandLine = CommandLineOptions.Parse(args);
            if (commandLine.ShowHelp)
            {
                Console.WriteLine(CommandLineOptions.Usage);
                return ExitSucceeded;
            }

            configPath = commandLine.ResolveConfigPath();
            host = BuildHost(configPath);
        }
        catch (UsageException e)
        {
            return ReportUsageError(e.Message);
        }
        catch (InvalidDataException e)
        {
            return ReportUsageError($"{e.Message} {e.GetBaseException().Message}");
        }

        using (host)
        {
            if (commandLine.IsLegacyForm)
            {
                host.Services.GetRequiredService<ILogger<Program>>().LogWarning("Positional arguments are deprecated; run with {Arguments} instead", commandLine.ToNamedForm());
            }

            if (!TryValidateOptions(host.Services, configPath))
            {
                return ExitUsageError;
            }

            return await RunAsync(host, commandLine.Groups, StopGracePeriod);
        }
    }

    internal static async Task<int> RunAsync(IHost host, IReadOnlyCollection<string> groups, TimeSpan gracePeriod)
    {
        ILogger logger = host.Services.GetRequiredService<ILogger<Program>>();
        CancellationToken stopping = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
        AsyncServiceScope scope = host.Services.CreateAsyncScope();
        Task<RunResult>? run = null;
        try
        {
            // Ctrl+C and SIGTERM stop the host, which cancels ApplicationStopping.
            await host.StartAsync();
            ICommandsExecutor executor = scope.ServiceProvider.GetRequiredService<ICommandsExecutor>();
            // On the thread pool: an executor may block on synchronous database work before its first await.
            run = Task.Run(() => executor.ExecuteCommands(groups, stopping), CancellationToken.None);
            RunResult result = await run.WaitAsync(stopping);
            return result == RunResult.Succeeded ? ExitSucceeded : ExitFailed;
        }
        catch (UsageException e)
        {
            return ReportUsageError(e.Message);
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            // Code that ignores the token (synchronous database work in some commands) must not hold the process.
            logger.LogWarning("Run cancelled; waiting up to {GracePeriod} for commands to stop", gracePeriod);
            if (run != null)
            {
                await Task.WhenAny(run, Task.Delay(gracePeriod, CancellationToken.None));
            }
            return ExitCancelled;
        }
        catch (Exception e)
        {
            logger.LogCritical(e, "Run failed");
            return ExitFailed;
        }
        finally
        {
            // Work abandoned after the grace period still uses the scope's DbContexts.
            if (run is null || run.IsCompleted)
            {
                await scope.DisposeAsync();
            }
            await host.StopAsync(CancellationToken.None);
        }
    }

    private static IHost BuildHost(string configPath)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });

        // Added last, so environment variables override config.json.
        builder.Configuration
            .AddJsonFile(configPath, optional: false, reloadOnChange: false)
            .AddEnvironmentVariables();

        builder.Services.Configure<ConsoleLifetimeOptions>(options => options.SuppressStatusMessages = true);

        builder.Logging.ClearProviders();
        builder.Logging.AddSimpleConsole(options =>
        {
            options.IncludeScopes = true;
            options.SingleLine = true;
            options.TimestampFormat = "HH:mm:ss ";
        });
        builder.Logging.AddProvider(new CustomFileLoggerProvider());
        builder.Logging.SetMinimumLevel(LogLevel.Information);
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);

        builder.Services.AddMarketplaceAnalytics(builder.Configuration);
        return builder.Build();
    }

    private static bool TryValidateOptions(IServiceProvider services, string configPath)
    {
        try
        {
            services.GetService<IStartupValidator>()?.Validate();
            return true;
        }
        catch (Exception e) when (e is OptionsValidationException or AggregateException)
        {
            IEnumerable<string> failures = e is AggregateException aggregate
                ? aggregate.Flatten().InnerExceptions.OfType<OptionsValidationException>().SelectMany(failure => failure.Failures)
                : ((OptionsValidationException)e).Failures;

            Console.Error.WriteLine($"Invalid configuration in {configPath}:");
            foreach (string failure in failures)
            {
                Console.Error.WriteLine($"  {failure}");
            }
            return false;
        }
    }

    private static int ReportUsageError(string message)
    {
        Console.Error.WriteLine(message);
        Console.Error.WriteLine("Run with --help for usage.");
        return ExitUsageError;
    }
}
