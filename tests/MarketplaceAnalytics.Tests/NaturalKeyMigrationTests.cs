using MarketplaceAnalytics.Configurable;
using MarketplaceAnalytics.Ozon;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Postings;
using MarketplaceAnalytics.Ozon.Stocks;
using MarketplaceAnalytics.WB;
using MarketplaceAnalytics.WB.Campaigns;
using MarketplaceAnalytics.WB.MpStatPrices;
using MarketplaceAnalytics.WB.NmReport;
using Microsoft.EntityFrameworkCore;

namespace MarketplaceAnalytics.Tests;

public sealed class NaturalKeyMigrationTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static readonly DateTime Morning = new(2026, 12, 10, 6, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Ozon_migration_keeps_the_newest_supply_order_posting_and_delivery()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (OzonContext context = database.Ozon())
        {
            await TestDatabase.MigrateToBeforeNaturalKeys(context);
        }

        await using (OzonContext context = database.LegacyOzon())
        {
            context.OzonSupplyOrders.AddRange(SupplyOrder("DRAFT"), SupplyOrder("COMPLETED"));
            context.OzonPostings.AddRange(Posting("old"), Posting("new"));
            context.OzonDeliveryItems.AddRange(Delivery("old"), Delivery("new"));
            await context.SaveChangesAsync(Token);
        }

        await using (OzonContext context = database.Ozon())
        {
            await TestDatabase.MigrateTo(context);
        }

        await using OzonContext check = database.Ozon();
        Assert.Equal("COMPLETED", Assert.Single(await check.OzonSupplyOrders.AsNoTracking().ToListAsync(Token)).state);
        Assert.Equal("new", Assert.Single(await check.OzonPostings.AsNoTracking().ToListAsync(Token)).status);
        Assert.Equal("new", Assert.Single(await check.OzonDeliveryItems.AsNoTracking().ToListAsync(Token)).status);
    }

    [Fact]
    public async Task Wildberries_migration_keeps_the_newest_stock_campaign_and_price_of_each_day()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (WbContext context = database.Wb())
        {
            await TestDatabase.MigrateToBeforeNaturalKeys(context);
        }

        await using (WbContext context = database.LegacyWb())
        {
            context.WbStocks.AddRange(WbStock(1, Morning), WbStock(2, Morning.AddHours(1)), WbStock(3, Morning.AddDays(1)));
            context.WbCampaigns.AddRange(Campaign(1, Morning), Campaign(2, Morning.AddHours(1)));
            context.WbMpStatPrices.AddRange(Price("old", Morning), Price("new", Morning.AddHours(1)));
            await context.SaveChangesAsync(Token);
        }

        await using (WbContext context = database.Wb())
        {
            await TestDatabase.MigrateTo(context);
        }

        await using WbContext check = database.Wb();
        Assert.Equal([(new DateOnly(2026, 12, 10), 2), (new DateOnly(2026, 12, 11), 3)],
            (await check.WbStocks.AsNoTracking().OrderBy(row => row.snapshot_date).ToListAsync(Token)).Select(row => (row.snapshot_date, row.quantity)));
        Assert.Equal(2, Assert.Single(await check.WbCampaigns.AsNoTracking().ToListAsync(Token)).views);
        Assert.Equal("new", Assert.Single(await check.WbMpStatPrices.AsNoTracking().ToListAsync(Token)).name);
    }

    [Fact]
    public async Task Migration_dates_cards_loaded_before_update_time_by_their_report_period_or_a_day_of_their_own()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (WbContext context = database.Wb())
        {
            await TestDatabase.MigrateToBeforeNaturalKeys(context);
        }

        await using (WbContext context = database.LegacyWb())
        {
            // Far past the lowest date PostgreSQL stores if a raw id were subtracted from 1999-12-31.
            await context.Database.ExecuteSqlRawAsync("SELECT setval(pg_get_serial_sequence('wb_nm_cards', 'id'), 3000000)", Token);
            context.WbNmCards.AddRange(Card("2024-07-01 00:00:00", views: 1), Card("2024-07-01 00:00:00", views: 2), Card("2024-07-02 00:00:00", views: 3),
                Card("", views: 4), Card("not a date", views: 5));
            await context.SaveChangesAsync(Token);
            await context.Database.ExecuteSqlRawAsync("UPDATE wb_nm_cards SET update_time = '0001-01-01 00:00:00+00'", Token);
        }

        await using (WbContext context = database.Wb())
        {
            await TestDatabase.MigrateTo(context);
        }

        await using WbContext check = database.Wb();
        List<CardModel> cards = await check.WbNmCards.AsNoTracking().Include(card => card.statistics).ThenInclude(statistics => statistics.selectedPeriod)
            .OrderBy(card => card.snapshot_date).ToListAsync(Token);
        Assert.Equal([(new DateOnly(2024, 7, 1), 2), (new DateOnly(2024, 7, 2), 3)],
            cards.Where(card => card.snapshot_date.Year >= 2000).Select(card => (card.snapshot_date, card.statistics.selectedPeriod.openCardCount)));
        Assert.Equal([(new DateOnly(1999, 12, 30), 4), (new DateOnly(1999, 12, 29), 5)],
            cards.Where(card => card.snapshot_date.Year < 2000).OrderBy(card => card.id).Select(card => (card.snapshot_date, card.statistics.selectedPeriod.openCardCount)));
    }

    [Fact]
    public async Task Multi_store_migration_keeps_the_newest_stock_of_each_day()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (ConfigurableContext context = database.Configurable())
        {
            await TestDatabase.MigrateToBeforeNaturalKeys(context);
        }

        await using (ConfigurableContext context = database.LegacyConfigurable())
        {
            context.OzonStocks.AddRange(
                new ConfigurableStockItemModel { store_id = "store", sku = 1, warehouse_name = "Tver", free_to_sell_amount = 1, update_time = Morning },
                new ConfigurableStockItemModel { store_id = "store", sku = 1, warehouse_name = "Tver", free_to_sell_amount = 2, update_time = Morning.AddHours(1) });
            context.WbStocks.AddRange(WbStock(1, Morning), WbStock(2, Morning.AddHours(1)));
            await context.SaveChangesAsync(Token);
        }

        await using (ConfigurableContext context = database.Configurable())
        {
            await TestDatabase.MigrateTo(context);
        }

        await using ConfigurableContext check = database.Configurable();
        Assert.Equal(2, Assert.Single(await check.OzonStocks.AsNoTracking().ToListAsync(Token)).free_to_sell_amount);
        Assert.Equal(2, Assert.Single(await check.WbStocks.AsNoTracking().ToListAsync(Token)).quantity);
    }

    private static Ozon.Orders.OrderModel SupplyOrder(string state) =>
        new() { store_id = "store", supply_order_id = 9, state = state, update_time = Morning };

    private static PostingModel Posting(string status) =>
        new() { store_id = "store", posting_id = "1-1", ozon_id = 5, status = status, update_time = Morning };

    private static DeliveryItemModel Delivery(string status) =>
        new() { store_id = "store", posting_number = "1-1", status = status, update_time = Morning };

    private static WB.Stocks.StockModel WbStock(int quantity, DateTime updateTime) =>
        new() { store_id = "store", barcode = "b", warehouseName = "Tula", quantity = quantity, update_time = updateTime };

    private static CampaignInfoModel Campaign(int views, DateTime updateTime) =>
        new() { store_id = "store", advertId = 5, views = views, update_time = updateTime };

    private static MpStatPricesModel Price(string name, DateTime updateTime) =>
        new() { store_id = "store", seller = "s", id = 7, name = name, update_time = updateTime };

    private static CardModel Card(string periodEnd, int views) => new()
    {
        store_id = "store",
        nmID = 7,
        update_time = Morning,
        @object = new WB.NmReport.Object(),
        stocks = new Stocks(),
        statistics = new Statistics
        {
            selectedPeriod = new SelectedPeriod { end = periodEnd, openCardCount = views, conversions = new Conversions() },
            previousPeriod = new PreviousPeriod { conversions = new Conversions() },
            periodComparison = new PeriodComparison { conversions = new Conversions() },
        },
    };
}
