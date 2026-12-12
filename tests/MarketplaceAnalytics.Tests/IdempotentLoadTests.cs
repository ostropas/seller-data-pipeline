using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Ozon;
using MarketplaceAnalytics.Ozon.Analytics;
using MarketplaceAnalytics.WB;
using MarketplaceAnalytics.WB.Orders;
using MarketplaceAnalytics.WB.ReportDetail;
using MarketplaceAnalytics.WB.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using System.Linq.Expressions;

namespace MarketplaceAnalytics.Tests;

public sealed class IdempotentLoadTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Updates_rows_with_the_same_key_instead_of_adding_them_again()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (WbContext context = database.Wb())
        {
            await TestDatabase.MigrateTo(context);
            await context.UpsertAsync([Report(1, retailAmount: 100), Report(2, retailAmount: 200)], ReportKey, Token);
        }

        await using (WbContext context = database.Wb())
        {
            await context.UpsertAsync([Report(2, retailAmount: 250), Report(3, retailAmount: 300)], ReportKey, Token);
        }

        await using WbContext check = database.Wb();
        Assert.Equal(
            [(1L, 100m), (2L, 250m), (3L, 300m)],
            (await check.WbReports.AsNoTracking().OrderBy(row => row.rrd_id).ToListAsync(Token)).Select(row => (row.rrd_id, row.retail_amount ?? 0)));
    }

    [Fact]
    public async Task Stores_money_to_the_kopeck()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (WbContext context = database.Wb())
        {
            await TestDatabase.MigrateTo(context);
            // A real column held about 7 significant digits and a double precision one about 15.
            await context.UpsertAsync([Sale("s-1", "S1", price: 12345678.91m), Sale("s-2", "S2", price: 0.1m)], SaleKey, Token);
            await context.UpsertAsync([Report(1, retailAmount: 123456789012345.67m)], ReportKey, Token);
        }

        await using WbContext check = database.Wb();
        Assert.Equal([12345678.91m, 0.1m],
            (await check.WbSales.AsNoTracking().OrderBy(row => row.saleID).ToListAsync(Token)).Select(row => row.totalPrice));
        Assert.Equal(123456789012345.67m, Assert.Single(await check.WbReports.AsNoTracking().ToListAsync(Token)).retail_amount);
    }

    [Fact]
    public async Task Keeps_the_last_row_when_one_batch_repeats_a_key()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using WbContext context = database.Wb();
        await TestDatabase.MigrateTo(context);

        await context.UpsertAsync([Report(7, retailAmount: 1), Report(7, retailAmount: 2)], ReportKey, Token);

        ReportModel row = Assert.Single(await context.WbReports.AsNoTracking().ToListAsync(Token));
        Assert.Equal(2, row.retail_amount);
    }

    [Fact]
    public async Task Keeps_the_same_key_apart_for_different_stores()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using WbContext context = database.Wb();
        await TestDatabase.MigrateTo(context);

        await context.UpsertAsync([Report(1, store: "a"), Report(1, store: "b")], ReportKey, Token);

        Assert.Equal(2, await context.WbReports.CountAsync(Token));
    }

    [Fact]
    public async Task Writes_batches_past_the_parameter_limit_in_one_transaction()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using WbContext context = database.Wb();
        await TestDatabase.MigrateTo(context);
        List<ReportModel> rows = Enumerable.Range(1, 3000).Select(rrdId => Report(rrdId)).ToList();
        ReportModel broken = Report(3001);
        broken.store_id = null!;
        rows.Add(broken);

        PostgresException error = await Assert.ThrowsAsync<PostgresException>(() => context.UpsertAsync(rows, ReportKey, Token));
        Assert.Equal(PostgresErrorCodes.NotNullViolation, error.SqlState);
        Assert.Equal(0, await context.WbReports.CountAsync(Token));

        rows.RemoveAt(rows.Count - 1);
        await context.UpsertAsync(rows, ReportKey, Token);
        Assert.Equal(3000, await context.WbReports.CountAsync(Token));
    }

    [Fact]
    public async Task Keeps_a_sale_and_its_return_that_share_an_srid()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using WbContext context = database.Wb();
        await TestDatabase.MigrateTo(context);

        await context.UpsertAsync([Sale("s-1", "S1"), Sale("s-1", "R1")], SaleKey, Token);
        await context.UpsertAsync([Sale("s-1", "S1"), Sale("s-1", "R1")], SaleKey, Token);

        Assert.Equal(["R1", "S1"], (await context.WbSales.AsNoTracking().Select(row => row.saleID).ToListAsync(Token)).Order());
    }

    [Fact]
    public async Task Collapses_repeated_sales_for_a_store_without_an_id()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using WbContext context = database.Wb();
        await TestDatabase.MigrateTo(context);

        await context.UpsertAsync([Sale("s-1", "S1", store: "", price: 1), Sale("s-1", "S1", store: "", price: 2)], SaleKey, Token);

        SaleModel sale = Assert.Single(await context.WbSales.AsNoTracking().ToListAsync(Token));
        Assert.Equal(2, sale.totalPrice);
    }

    [Fact]
    public async Task Inserts_every_order_without_an_srid()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using WbContext context = database.Wb();
        await TestDatabase.MigrateTo(context);

        await context.UpsertAsync([Order(null), Order(null), Order("o-1"), Order("o-1")], OrderKey, Token);
        await context.UpsertAsync([Order("o-1")], OrderKey, Token);

        Assert.Equal(3, await context.WbOrders.CountAsync(Token));
    }

    [Fact]
    public async Task Rerunning_the_weekly_report_does_not_duplicate_it()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (WbContext context = database.Wb())
        {
            await TestDatabase.MigrateTo(context);
        }

        for (int run = 0; run < 2; run++)
        {
            int page = 0;
            StubHttpMessageHandler handler = new(_ => page++ == 0 ? """[{"rrd_id":1,"currency_name":"RUB"},{"rrd_id":2,"currency_name":"RUB"}]""" : "[]");
            await using WbContext context = database.Wb();
            ReportDetailCommand command = new(new WbApiClient(handler.CreateClient("https://statistics-api.wildberries.ru/")), context,
                NullLogger<ReportDetailCommand>.Instance, new AdditionalInfo("store", "", TimeProvider.System), new RunStart(new InstantTimeProvider(Tuesday)), new InstantTimeProvider(Tuesday));

            await command.Execute(Token);
        }

        await using WbContext check = database.Wb();
        Assert.Equal(2, await check.WbReports.CountAsync(Token));
    }

    [Fact]
    public async Task Migration_keeps_the_newest_copy_of_each_duplicated_row()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (WbContext context = database.Wb())
        {
            await TestDatabase.MigrateTo(context, "20240728153153_AddUpdateTimeToCardModel");
            context.WbReports.AddRange(Report(1, retailAmount: 1), Report(1, retailAmount: 2), Report(2, retailAmount: 3));
            context.WbSales.AddRange(Sale("", "S1", price: 1), Sale("", "S1", price: 2), Sale("s-2", "S2", price: 3), Sale("s-2", "R2", price: 4));
            context.WbOrders.AddRange(Order(""), Order(""), Order("o-1"), Order("o-1"));
            await context.SaveChangesAsync(Token);
        }

        await using (OzonContext context = database.Ozon())
        {
            await TestDatabase.MigrateTo(context, "20240811120436_Posting");
            context.OzonAnalytics.AddRange(Analytics("sku", "2026-12-01", revenue: 1), Analytics("sku", "2026-12-01", revenue: 2),
                Analytics("sku", "2026-12-02", revenue: 3));
            await context.SaveChangesAsync(Token);
        }

        await using WbContext wb = database.Wb();
        await TestDatabase.MigrateTo(wb);
        await using OzonContext ozon = database.Ozon();
        await TestDatabase.MigrateTo(ozon);

        Assert.Equal([(1L, 2m), (2L, 3m)],
            (await wb.WbReports.AsNoTracking().OrderBy(row => row.rrd_id).ToListAsync(Token)).Select(row => (row.rrd_id, row.retail_amount ?? 0)));
        Assert.Equal([("S1", 2m), ("S2", 3m), ("R2", 4m)],
            (await wb.WbSales.AsNoTracking().OrderBy(row => row.id).ToListAsync(Token)).Select(row => (row.saleID, row.totalPrice)));
        Assert.Equal([null, null, "o-1"],
            (await wb.WbOrders.AsNoTracking().OrderBy(row => row.id).ToListAsync(Token)).Select(row => row.srid));
        Assert.Equal([("2026-12-01", 2m), ("2026-12-02", 3m)],
            (await ozon.OzonAnalytics.AsNoTracking().OrderBy(row => row.ozon_date).ToListAsync(Token)).Select(row => (row.ozon_date, row.revenue)));
    }

    private static readonly DateTimeOffset Tuesday = new(2026, 12, 8, 6, 0, 0, TimeSpan.Zero);

    private static ReportModel Report(long rrdId, decimal retailAmount = 0, string store = "store") => new()
    {
        rrd_id = rrdId,
        retail_amount = retailAmount,
        store_id = store,
        currency_name = "RUB",
        update_time = new DateTime(2026, 12, 8, 6, 0, 0, DateTimeKind.Utc),
    };

    private static readonly Expression<Func<ReportModel, object>> ReportKey = row => new { row.store_id, row.rrd_id };
    private static readonly Expression<Func<SaleModel, object>> SaleKey = row => new { row.store_id, row.saleID };
    private static readonly Expression<Func<OrderModel, object>> OrderKey = row => new { row.store_id, row.srid };

    private static OrderModel Order(string? srid) => new()
    {
        srid = srid,
        store_id = "store",
        update_time = new DateTime(2026, 12, 8, 6, 0, 0, DateTimeKind.Utc),
    };

    private static SaleModel Sale(string srid, string saleId, string store = "store", decimal price = 0) => new()
    {
        srid = srid,
        saleID = saleId,
        totalPrice = price,
        store_id = store,
        update_time = new DateTime(2026, 12, 8, 6, 0, 0, DateTimeKind.Utc),
    };

    private static AnalyticsModel Analytics(string sku, string day, decimal revenue) => new()
    {
        ozon_id = sku,
        ozon_date = day,
        revenue = revenue,
        store_id = "store",
        update_time = new DateTime(2026, 12, 8, 6, 0, 0, DateTimeKind.Utc),
    };

    private sealed class InstantTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            ThreadPool.QueueUserWorkItem(_ => callback(state));
            return new FiredTimer();
        }

        private sealed class FiredTimer : ITimer
        {
            public bool Change(TimeSpan dueTime, TimeSpan period) => false;

            public void Dispose()
            {
            }

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
