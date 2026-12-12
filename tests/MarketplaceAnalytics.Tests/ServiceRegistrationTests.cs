using MarketplaceAnalytics.Ozon;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MarketplaceAnalytics.Tests;

public sealed class ServiceRegistrationTests
{
    private const string ConnectionString = "Host=localhost;Database=marketplace;Username=marketplace;Password=marketplace";

    private static readonly Dictionary<string, string?> OzonSection = new()
    {
        ["OzonSettings:ClientId"] = "client",
        ["OzonSettings:ApiKey"] = "key",
        ["OzonSettings:ConnectionString"] = ConnectionString,
    };

    private static readonly Dictionary<string, string?> WildberriesSection = new()
    {
        ["WbSettings:AuthKey"] = "statistics",
        ["WbSettings:ConnectionString"] = ConnectionString,
    };

    [Fact]
    public void Ozon_section_registers_the_ozon_groups()
    {
        Assert.Equal(
            ["OzonAnalytics", "OzonDailyDelivery", "OzonDelivery", "OzonOrder", "OzonPosting", "OzonStock"],
            RegisteredGroups(OzonSection));
    }

    [Fact]
    public void Wildberries_section_registers_the_statistics_groups_only()
    {
        Assert.Equal(["WbOrder", "WbReport", "WbSale", "WbStock"], RegisteredGroups(WildberriesSection));
    }

    [Fact]
    public void Optional_wildberries_tokens_enable_their_groups()
    {
        Dictionary<string, string?> settings = new(WildberriesSection)
        {
            ["WbSettings:SuppliersApiKey"] = "analytics",
            ["WbSettings:AdvertApiKey"] = "advert",
            ["WbSettings:MpStatApiKey"] = "mpstats",
            ["WbSettings:MpStatSellers:0"] = "Seller",
        };

        Assert.Equal(
            ["WbCampaign", "WbNmReport", "WbOrder", "WbPrices", "WbReport", "WbSale", "WbStock"],
            RegisteredGroups(settings));
    }

    [Fact]
    public void Blank_optional_tokens_leave_their_groups_off()
    {
        Dictionary<string, string?> settings = new(WildberriesSection)
        {
            ["WbSettings:AdvertApiKey"] = " ",
            ["WbSettings:MpStatApiKey"] = "",
        };

        Assert.Equal(["WbOrder", "WbReport", "WbSale", "WbStock"], RegisteredGroups(settings));
    }

    [Fact]
    public void Configuration_without_any_section_is_rejected()
    {
        Assert.Throws<UsageException>(() => CreateProvider(new() { ["StoreId"] = "store" }));
    }

    [Fact]
    public void Missing_required_keys_fail_validation_on_start()
    {
        using ServiceProvider provider = CreateProvider(new()
        {
            ["OzonSettings:ClientId"] = "client",
            ["WbSettings:AuthKey"] = "statistics",
            ["WbSettings:ConnectionString"] = ConnectionString,
        });

        OptionsValidationException error = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IStartupValidator>().Validate());

        Assert.Equal(typeof(OzonOptions), error.OptionsType);
        Assert.Contains(error.Failures, failure => failure.Contains("ApiKey"));
        Assert.Contains(error.Failures, failure => failure.Contains("ConnectionString"));
    }

    [Fact]
    public void Configurable_section_selects_multi_store_mode()
    {
        Dictionary<string, string?> settings = new(OzonSection)
        {
            ["Configurable:ConnectionString"] = ConnectionString,
        };

        using ServiceProvider provider = CreateProvider(settings);
        using IServiceScope scope = provider.CreateScope();

        Assert.IsType<Program.ConfigurableExecutor>(scope.ServiceProvider.GetRequiredService<ICommandsExecutor>());
        Assert.Empty(scope.ServiceProvider.GetServices<ICommand>());
    }

    [Fact]
    public void Reads_the_run_start_from_the_clock_once_for_every_command()
    {
        DateTimeOffset start = new(2026, 12, 8, 23, 0, 0, TimeSpan.Zero);
        using ServiceProvider provider = CreateProvider(OzonSection, new HourPerReadClock(start));

        using IServiceScope first = provider.CreateScope();
        using IServiceScope second = provider.CreateScope();

        Assert.Equal(start.UtcDateTime, first.ServiceProvider.GetRequiredService<RunStart>().Utc);
        Assert.Same(first.ServiceProvider.GetRequiredService<RunStart>(), second.ServiceProvider.GetRequiredService<RunStart>());
    }

    private static List<string> RegisteredGroups(Dictionary<string, string?> settings)
    {
        using ServiceProvider provider = CreateProvider(settings);
        provider.GetRequiredService<IStartupValidator>().Validate();

        using IServiceScope scope = provider.CreateScope();
        return scope.ServiceProvider.GetServices<ICommand>()
            .Select(command => command.GetGroup())
            .Distinct()
            .Order()
            .ToList();
    }

    private static ServiceProvider CreateProvider(Dictionary<string, string?> settings, TimeProvider? clock = null)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        ServiceCollection services = new();
        services.AddLogging();
        if (clock is not null)
        {
            services.AddSingleton(clock);
        }

        services.AddMarketplaceAnalytics(configuration);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private sealed class HourPerReadClock(DateTimeOffset start) : TimeProvider
    {
        private int _reads;

        public override DateTimeOffset GetUtcNow() => start.AddHours(_reads++);
    }
}
