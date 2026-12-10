using System.Runtime.CompilerServices;
using MarketplaceAnalytics.Configurable;
using MarketplaceAnalytics.Ozon;
using MarketplaceAnalytics.WB;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace MarketplaceAnalytics.Tests;

// A throwaway database on the PostgreSQL server named by MARKETPLACE_TEST_DB, e.g. the compose one:
// "Host=localhost;Username=marketplace;Password=marketplace". Tests that need it are skipped without it.
internal sealed class TestDatabase : IAsyncDisposable
{
    private const string ServerVariable = "MARKETPLACE_TEST_DB";

    private readonly string _server;

    private TestDatabase(string server, string name)
    {
        _server = server;
        ConnectionString = new NpgsqlConnectionStringBuilder(server) { Database = name }.ConnectionString;
    }

    public string ConnectionString { get; }

    [ModuleInitializer]
    internal static void UseLegacyTimestampsLikeTheApp() => AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

    public static async Task<TestDatabase> Create()
    {
        string? server = Environment.GetEnvironmentVariable(ServerVariable);
        // CI provides the server, so a missing variable there is a broken workflow, not a reason to skip.
        if (string.IsNullOrEmpty(server) && Environment.GetEnvironmentVariable("CI") == "true")
        {
            Assert.Fail($"{ServerVariable} is not set in CI");
        }

        Assert.SkipWhen(string.IsNullOrEmpty(server), $"{ServerVariable} is not set");

        TestDatabase database = new(server!, "marketplace_test_" + Guid.NewGuid().ToString("N"));
        await database.Admin($"CREATE DATABASE \"{new NpgsqlConnectionStringBuilder(database.ConnectionString).Database}\"");
        return database;
    }

    public OzonContext Ozon() => new(Options<OzonContext>());

    public WbContext Wb() => new(Options<WbContext>());

    public ConfigurableContext Configurable() => new(Options<ConfigurableContext>());

    // The schema before AddNaturalKeys: no snapshot_date, no unique keys. Only for seeding rows the migration cleans up.
    public OzonContext LegacyOzon() => new LegacyOzonContext(Options<OzonContext>());

    public WbContext LegacyWb() => new LegacyWbContext(Options<WbContext>());

    public ConfigurableContext LegacyConfigurable() => new LegacyConfigurableContext(Options<ConfigurableContext>());

    private sealed class LegacyConfigurableContext(DbContextOptions<ConfigurableContext> options) : ConfigurableContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Ozon.Stocks.ConfigurableStockItemModel>().Ignore(row => row.snapshot_date);
            modelBuilder.Entity<WB.Stocks.StockModel>().Ignore(row => row.snapshot_date);
        }
    }

    private sealed class LegacyOzonContext(DbContextOptions<OzonContext> options) : OzonContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Ozon.Stocks.StockItemModel>().Ignore(row => row.snapshot_date);
            modelBuilder.Entity<Ozon.Delivery.DailyDeliveryItemModel>().Ignore(row => row.snapshot_date);
        }
    }

    private sealed class LegacyWbContext(DbContextOptions<WbContext> options) : WbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WB.Stocks.StockModel>().Ignore(row => row.snapshot_date);
            modelBuilder.Entity<WB.MpStatPrices.MpStatPricesModel>().Ignore(row => row.snapshot_date);
            modelBuilder.Entity<WB.NmReport.CardModel>().Ignore(row => row.snapshot_date);
            modelBuilder.Entity<WB.Campaigns.CampaignInfoModel>().Ignore(row => row.snapshot_date);
        }
    }

    // With the legacy timestamp switch the runtime model maps DateTime to timestamp while the snapshots say timestamptz,
    // so EF reports pending changes that `dotnet ef migrations has-pending-model-changes` does not.
    private DbContextOptions<T> Options<T>() where T : DbContext =>
        new DbContextOptionsBuilder<T>()
            .UseNpgsql(ConnectionString)
            .UseSnakeCaseNamingConvention()
            .ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options;

    public static Task MigrateTo(DbContext context, string? migration = null) =>
        context.GetService<IMigrator>().MigrateAsync(migration, TestContext.Current.CancellationToken);

    public static Task MigrateToBeforeNaturalKeys(DbContext context)
    {
        List<string> migrations = context.Database.GetMigrations().ToList();
        return MigrateTo(context, migrations[migrations.FindIndex(migration => migration.EndsWith("_AddNaturalKeys")) - 1]);
    }

    public async ValueTask DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await Admin($"DROP DATABASE IF EXISTS \"{new NpgsqlConnectionStringBuilder(ConnectionString).Database}\" WITH (FORCE)");
    }

    private async Task Admin(string sql)
    {
        await using NpgsqlConnection connection = new(new NpgsqlConnectionStringBuilder(_server) { Database = "postgres" }.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using NpgsqlCommand command = new(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
