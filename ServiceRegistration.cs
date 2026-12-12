using MarketplaceAnalytics.ApiClients;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Configurable;
using MarketplaceAnalytics.Ozon;
using MarketplaceAnalytics.Ozon.Analytics;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Orders;
using MarketplaceAnalytics.Ozon.Postings;
using MarketplaceAnalytics.WB;
using MarketplaceAnalytics.WB.MpStatPrices;
using MarketplaceAnalytics.WB.NmReport;
using MarketplaceAnalytics.WB.ReportDetail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace MarketplaceAnalytics;

internal static class ServiceRegistration
{
    public static IServiceCollection AddMarketplaceAnalytics(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<RunStart>();
        services.TryAddSingleton(ApiResilienceSettings.Default);
        services.AddOptions<StoreOptions>().Bind(configuration);
        services.AddTransient<IAdditionalInfo>(provider =>
            new AdditionalInfo(provider.GetRequiredService<IOptions<StoreOptions>>().Value.StoreId, "", provider.GetRequiredService<TimeProvider>()));

        if (configuration.GetSection(ConfigurableOptions.SectionName).Exists())
        {
            AddMultiStoreMode(services, configuration);
            return services;
        }

        bool hasOzon = AddOzon(services, configuration);
        bool hasWb = AddWildberries(services, configuration);
        if (!hasOzon && !hasWb)
        {
            throw new UsageException(
                $"The configuration has no {OzonOptions.SectionName}, {WbOptions.SectionName} " +
                $"or {ConfigurableOptions.SectionName} section, so there is nothing to run.");
        }

        services.AddScoped<ICommandsExecutor, CommandsExecutor>();
        return services;
    }

    private static void AddMultiStoreMode(IServiceCollection services, IConfiguration configuration)
    {
        AddValidatedOptions<ConfigurableOptions>(services, configuration.GetSection(ConfigurableOptions.SectionName));

        services.AddScoped<ICommandsExecutor, Program.ConfigurableExecutor>();
        services.AddHttpClient(OzonApiClient.OzonApiClientFactory.HttpClientName, httpClient => httpClient.BaseAddress = OzonApiClient.BaseAddress)
            .AddApiResilience();
        services.AddHttpClient(WbApiClient.WbApiClientFactory.HttpClientName, httpClient => httpClient.BaseAddress = WbApiClient.BaseAddress)
            .AddApiResilience();
        services.AddSingleton<WbApiClient.WbApiClientFactory>();
        services.AddSingleton<OzonApiClient.OzonApiClientFactory>();
        services.AddDbContext<ConfigurableContext>((provider, options) =>
        {
            string connectionString = provider.GetRequiredService<IOptions<ConfigurableOptions>>().Value.ConnectionString;
            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();
        }, contextLifetime: ServiceLifetime.Transient);
    }

    private static bool AddOzon(IServiceCollection services, IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection(OzonOptions.SectionName);
        if (!section.Exists())
        {
            return false;
        }

        AddValidatedOptions<OzonOptions>(services, section);

        services.AddDbContext<OzonContext>((provider, options) =>
        {
            string connectionString = provider.GetRequiredService<IOptions<OzonOptions>>().Value.ConnectionString;
            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();
        }, contextLifetime: ServiceLifetime.Transient);

        services.AddHttpClient<OzonApiClient>((provider, httpClient) =>
        {
            OzonOptions ozon = provider.GetRequiredService<IOptions<OzonOptions>>().Value;
            httpClient.DefaultRequestHeaders.Add("Client-Id", ozon.ClientId);
            httpClient.DefaultRequestHeaders.Add("Api-Key", ozon.ApiKey);
            httpClient.BaseAddress = OzonApiClient.BaseAddress;
        }).AddApiResilience();
        services.AddHttpClient<OzonReportFileClient>().AddApiResilience();

        services.AddTransient<ICommand, Ozon.Stocks.StockCommand>();
        services.AddTransient<ICommand, DeliveryCommand>();
        services.AddTransient<ICommand, DailyDeliveryCommand>();
        services.AddTransient<ICommand, AnalyticsCommand>();
        services.AddTransient<ICommand, Ozon.Orders.OrderCommand>();
        services.AddTransient<ICommand, PostingCommand>();
        return true;
    }

    private static bool AddWildberries(IServiceCollection services, IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection(WbOptions.SectionName);
        if (!section.Exists())
        {
            return false;
        }

        WbOptions wb = section.Get<WbOptions>() ?? new WbOptions();
        MpStatsOptions mpStats = section.Get<MpStatsOptions>() ?? new MpStatsOptions();

        AddValidatedOptions<WbOptions>(services, section);

        services.AddDbContext<WbContext>((provider, options) =>
        {
            string connectionString = provider.GetRequiredService<IOptions<WbOptions>>().Value.ConnectionString;
            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();
        }, contextLifetime: ServiceLifetime.Transient);

        services.AddHttpClient<WbApiClient>((provider, httpClient) =>
        {
            httpClient.DefaultRequestHeaders.Add("Authorization", provider.GetRequiredService<IOptions<WbOptions>>().Value.AuthKey);
            httpClient.BaseAddress = WbApiClient.BaseAddress;
        }).AddApiResilience();

        services.AddTransient<ICommand, ReportDetailCommand>();
        services.AddTransient<ICommand, WB.Stocks.StockCommand>();
        services.AddTransient<ICommand, WB.Sales.SaleCommand>();
        services.AddTransient<ICommand, WB.Orders.OrderCommand>();

        if (wb.HasSuppliersApi)
        {
            services.AddHttpClient<WbSuppliersApiClient>((provider, httpClient) =>
            {
                httpClient.DefaultRequestHeaders.Add("Authorization", provider.GetRequiredService<IOptions<WbOptions>>().Value.SuppliersApiKey);
                httpClient.BaseAddress = new Uri("https://seller-analytics-api.wildberries.ru/");
            }).AddApiResilience();
            services.AddTransient<ICommand, NmCommand>();
        }

        if (wb.HasAdvertApi)
        {
            services.AddHttpClient<WbAdvertApiClient>((provider, httpClient) =>
            {
                httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {provider.GetRequiredService<IOptions<WbOptions>>().Value.AdvertApiKey}");
                httpClient.BaseAddress = new Uri("https://advert-media-api.wb.ru/");
            }).AddApiResilience();
            services.AddTransient<ICommand, WB.Campaigns.CampaignCommand>();
        }

        if (!string.IsNullOrWhiteSpace(mpStats.ApiKey))
        {
            AddValidatedOptions<MpStatsOptions>(services, section);
            services.AddHttpClient<WbMPStatApiClient>((provider, httpClient) =>
            {
                httpClient.DefaultRequestHeaders.Add("X-Mpstats-TOKEN", provider.GetRequiredService<IOptions<MpStatsOptions>>().Value.ApiKey);
                httpClient.BaseAddress = new Uri("https://mpstats.io/");
            }).AddApiResilience();
            services.AddTransient<ICommand, MpStatPricesCommand>();
        }

        return true;
    }

    private static void AddValidatedOptions<TOptions>(IServiceCollection services, IConfigurationSection section)
        where TOptions : class
    {
        services.AddOptions<TOptions>()
            .Bind(section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }
}
