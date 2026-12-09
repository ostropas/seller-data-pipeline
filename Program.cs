using MarketplaceAnalytics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

partial class Program
{
    private const int ExitUsageError = 2;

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
                return 0;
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
                host.Services.GetRequiredService<ILogger<Program>>().LogWarning(
                    "Positional arguments are deprecated; run with {Arguments} instead",
                    commandLine.ToNamedForm());
            }

            // The host is not started: commands do not observe cancellation yet, and the console
            // lifetime would swallow Ctrl+C until they finish. Options are validated here instead.
            if (!TryValidateOptions(host.Services, configPath))
            {
                return ExitUsageError;
            }

            await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
            ICommandsExecutor executor = scope.ServiceProvider.GetRequiredService<ICommandsExecutor>();
            try
            {
                await executor.ExecuteCommands(commandLine.Groups);
            }
            catch (UsageException e)
            {
                return ReportUsageError(e.Message);
            }
        }

        return 0;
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
