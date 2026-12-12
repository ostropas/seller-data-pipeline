using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Configurable;
using MarketplaceAnalytics.Configurable.Tokens;
using MarketplaceAnalytics.Ozon;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Stocks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarketplaceAnalytics.Tests;

public sealed class SnapshotLoadTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static readonly DateTimeOffset Morning = new(2026, 12, 10, 6, 0, 0, TimeSpan.Zero);

    private const string TwoStocks = """{"result":{"rows":[{"sku":1,"warehouse_name":"Tver","free_to_sell_amount":5},{"sku":2,"warehouse_name":"Tver","free_to_sell_amount":7}]}}""";

    [Fact]
    public async Task Rerunning_stocks_on_the_same_day_updates_that_days_snapshot_and_the_next_day_adds_one()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (OzonContext context = database.Ozon())
        {
            await TestDatabase.MigrateTo(context);
        }

        await RunOzonStocks(database, Morning, freeToSell: 5);
        await RunOzonStocks(database, Morning.AddHours(10), freeToSell: 9);
        await RunOzonStocks(database, Morning.AddDays(1), freeToSell: 3);

        await using OzonContext check = database.Ozon();
        Assert.Equal(
            [(new DateOnly(2026, 12, 10), 1L, 9), (new DateOnly(2026, 12, 10), 2L, 9), (new DateOnly(2026, 12, 11), 1L, 3), (new DateOnly(2026, 12, 11), 2L, 3)],
            (await check.OzonStocks.AsNoTracking().OrderBy(row => row.snapshot_date).ThenBy(row => row.sku).ToListAsync(Token))
                .Select(row => (row.snapshot_date, row.sku, row.free_to_sell_amount)));
    }

    [Fact]
    public async Task Rerunning_stocks_on_the_same_day_drops_rows_the_later_run_no_longer_returns()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (OzonContext context = database.Ozon())
        {
            await TestDatabase.MigrateTo(context);
        }

        await RunOzonStocks(database, Morning.AddDays(-1), freeToSell: 4);
        await RunOzonStocks(database, Morning, freeToSell: 5);
        await RunOzonStocks(database, Morning.AddHours(10), freeToSell: 9, page: """{"result":{"rows":[{"sku":1,"warehouse_name":"Tver","free_to_sell_amount":9}]}}""");

        await using OzonContext check = database.Ozon();
        Assert.Equal(
            [(new DateOnly(2026, 12, 9), 1L), (new DateOnly(2026, 12, 9), 2L), (new DateOnly(2026, 12, 10), 1L)],
            (await check.OzonStocks.AsNoTracking().OrderBy(row => row.snapshot_date).ThenBy(row => row.sku).ToListAsync(Token))
                .Select(row => (row.snapshot_date, row.sku)));
    }

    [Fact]
    public async Task Rerunning_daily_deliveries_replaces_a_posting_and_its_products()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (OzonContext context = database.Ozon())
        {
            await TestDatabase.MigrateTo(context);
        }

        await RunDailyDeliveries(database, status: "delivering");
        await RunDailyDeliveries(database, status: "delivered");

        await using OzonContext check = database.Ozon();
        DailyDeliveryItemModel delivery = Assert.Single(await check.OzonDailyDeliveryItems.AsNoTracking().Include(row => row.products).ToListAsync(Token));
        Assert.Equal("delivered", delivery.status);
        Assert.Equal([11, 12], delivery.products.Select(product => product.sku).Order());
        Assert.Equal(2, await check.Set<DailyProduct>().CountAsync(Token));
    }

    [Fact]
    public async Task Multi_store_stocks_write_every_store_without_duplicating_on_a_rerun()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (ConfigurableContext context = database.Configurable())
        {
            await TestDatabase.MigrateTo(context);
            context.OzonTokens.AddRange(
                new OzonTokensModel { Name = "first", GroupName = "group", ClientId = "1", ApiKey = "k1" },
                new OzonTokensModel { Name = "second", GroupName = "group", ClientId = "2", ApiKey = "k2" });
            await context.SaveChangesAsync(Token);
        }

        for (int run = 0; run < 2; run++)
        {
            await using ConfigurableContext context = database.Configurable();
            StubHttpClientFactory clients = new(() => new StubHttpMessageHandler(body => body.Contains("\"offset\":0") ? TwoStocks : """{"result":{"rows":[]}}"""));
            Program.ConfigurableExecutor executor = new(context, new WbApiClient.WbApiClientFactory(clients), new OzonApiClient.OzonApiClientFactory(clients),
                NullLogger<Program.ConfigurableExecutor>.Instance, new FixedTimeProvider(Morning), new RunStart(new FixedTimeProvider(Morning)));

            Assert.Equal(RunResult.Succeeded, await executor.ExecuteCommands([], Token));
        }

        await using ConfigurableContext check = database.Configurable();
        Assert.Equal(
            [("first", 1L), ("first", 2L), ("second", 1L), ("second", 2L)],
            (await check.OzonStocks.AsNoTracking().OrderBy(row => row.store_id).ThenBy(row => row.sku).ToListAsync(Token)).Select(row => (row.store_id, row.sku)));
    }

    [Fact]
    public async Task One_failed_store_does_not_fail_the_stores_after_it()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (ConfigurableContext context = database.Configurable())
        {
            await TestDatabase.MigrateTo(context);
            context.OzonTokens.AddRange(
                new OzonTokensModel { Name = "broken", GroupName = "group", ClientId = "1", ApiKey = "k1" },
                new OzonTokensModel { Name = "first", GroupName = "group", ClientId = "2", ApiKey = "k2" });
            context.WbTokens.AddRange(new WbTokensModel { Name = "wb-a", AuthKey = "a" }, new WbTokensModel { Name = "wb-b", AuthKey = "b" });
            await context.SaveChangesAsync(Token);
        }

        RunResult result;
        await using (ConfigurableContext context = database.Configurable())
        {
            Program.ConfigurableExecutor executor = new(context, new WbApiClient.WbApiClientFactory(new RequestStubClientFactory(StocksPerStore)),
                new OzonApiClient.OzonApiClientFactory(new RequestStubClientFactory(StocksPerStore)),
                NullLogger<Program.ConfigurableExecutor>.Instance, new FixedTimeProvider(Morning), new RunStart(new FixedTimeProvider(Morning)));
            result = await executor.ExecuteCommands([], Token);
        }

        Assert.Equal(RunResult.CommandsFailed, result);
        await using ConfigurableContext check = database.Configurable();
        Assert.Equal([("first", 1L), ("first", 2L)],
            (await check.OzonStocks.AsNoTracking().OrderBy(row => row.sku).ToListAsync(Token)).Select(row => (row.store_id, row.sku)));
        Assert.Equal(["wb-b"], await check.WbStocks.AsNoTracking().Select(row => row.store_id).ToListAsync(Token));
    }

    [Fact]
    public async Task Stores_sharing_a_name_are_skipped_and_the_run_fails()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (ConfigurableContext context = database.Configurable())
        {
            await TestDatabase.MigrateTo(context);
            context.OzonTokens.AddRange(
                new OzonTokensModel { Name = "main", GroupName = "north", ClientId = "2", ApiKey = "k1" },
                new OzonTokensModel { Name = "main", GroupName = "south", ClientId = "3", ApiKey = "k2" });
            context.WbTokens.AddRange(new WbTokensModel { Name = "main", AuthKey = "b" }, new WbTokensModel { Name = "main", AuthKey = "c" });
            await context.SaveChangesAsync(Token);
        }

        RequestStubClientFactory clients = new(StocksPerStore);
        await using (ConfigurableContext context = database.Configurable())
        {
            Program.ConfigurableExecutor executor = new(context, new WbApiClient.WbApiClientFactory(clients), new OzonApiClient.OzonApiClientFactory(clients),
                NullLogger<Program.ConfigurableExecutor>.Instance, new FixedTimeProvider(Morning), new RunStart(new FixedTimeProvider(Morning)));
            Assert.Equal(RunResult.CommandsFailed, await executor.ExecuteCommands([], Token));
        }

        Assert.Equal(0, clients.Requests);
        await using ConfigurableContext check = database.Configurable();
        Assert.Equal(0, await check.OzonStocks.CountAsync(Token));
        Assert.Equal(0, await check.WbStocks.CountAsync(Token));
    }

    private static string StocksPerStore(HttpRequestMessage request, string body)
    {
        if (request.Headers.Contains("Authorization"))
        {
            return request.Headers.GetValues("Authorization").Single() == "a"
                ? """[{"barcode":"b1","warehouseName":null,"quantity":3}]"""
                : """[{"barcode":"b1","warehouseName":"Tula","quantity":3}]""";
        }

        if (!body.Contains("\"offset\":0"))
        {
            return """{"result":{"rows":[]}}""";
        }

        return request.Headers.GetValues("Client-Id").Single() == "1"
            ? """{"result":{"rows":[{"sku":1,"warehouse_name":null,"free_to_sell_amount":5}]}}"""
            : TwoStocks;
    }

    [Fact]
    public async Task Migration_dates_old_snapshots_and_keeps_one_copy_of_a_posting_per_day_with_its_products()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (OzonContext context = database.Ozon())
        {
            await TestDatabase.MigrateTo(context, "20240811120436_Posting");
        }

        DateTime morning = new(2026, 12, 10, 6, 0, 0, DateTimeKind.Utc);
        await using (OzonContext context = database.LegacyOzon())
        {
            context.OzonStocks.AddRange(
                new StockItemModel { store_id = "store", sku = 1, warehouse_name = "Tver", free_to_sell_amount = 1, update_time = morning },
                new StockItemModel { store_id = "store", sku = 1, warehouse_name = "Tver", free_to_sell_amount = 2, update_time = morning.AddHours(17) },
                new StockItemModel { store_id = "store", sku = 1, warehouse_name = "Tver", free_to_sell_amount = 3, update_time = morning.AddHours(19) });
            context.OzonDailyDeliveryItems.AddRange(
                DailyDelivery("yesterday", morning.AddDays(-1), 1),
                DailyDelivery("old", morning, 11),
                DailyDelivery("new", morning.AddHours(1), 21, 22));
            await context.SaveChangesAsync(Token);
        }

        await using (OzonContext context = database.Ozon())
        {
            await TestDatabase.MigrateTo(context);
        }

        await using OzonContext check = database.Ozon();
        Assert.Equal([(new DateOnly(2026, 12, 10), 2), (new DateOnly(2026, 12, 11), 3)],
            (await check.OzonStocks.AsNoTracking().OrderBy(row => row.snapshot_date).ToListAsync(Token)).Select(row => (row.snapshot_date, row.free_to_sell_amount)));
        Assert.Equal([("yesterday", 1), ("new", 2)],
            (await check.OzonDailyDeliveryItems.AsNoTracking().Include(row => row.products).OrderBy(row => row.snapshot_date).ToListAsync(Token))
                .Select(row => (row.status, row.products.Count)));
        Assert.Equal(3, await check.Set<DailyProduct>().CountAsync(Token));
    }

    [Fact]
    public async Task Migration_drops_duplicated_nm_cards_with_their_conversions()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (WB.WbContext context = database.Wb())
        {
            await TestDatabase.MigrateTo(context, "20240728153153_AddUpdateTimeToCardModel");
        }

        DateTime morning = new(2026, 12, 10, 6, 0, 0, DateTimeKind.Utc);
        await using (WB.WbContext context = database.LegacyWb())
        {
            context.WbNmCards.AddRange(Card(morning), Card(morning.AddHours(1)));
            await context.SaveChangesAsync(Token);
        }

        await using (WB.WbContext context = database.Wb())
        {
            await TestDatabase.MigrateTo(context);
        }

        await using WB.WbContext check = database.Wb();
        Assert.Equal(1, await check.WbNmCards.CountAsync(Token));
        Assert.Equal(3, await check.Set<WB.NmReport.Conversions>().CountAsync(Token));
    }

    private static WB.NmReport.CardModel Card(DateTime updateTime) => new()
    {
        store_id = "store",
        nmID = 7,
        update_time = updateTime,
        @object = new WB.NmReport.Object(),
        stocks = new WB.NmReport.Stocks(),
        statistics = new WB.NmReport.Statistics
        {
            selectedPeriod = new WB.NmReport.SelectedPeriod { conversions = new WB.NmReport.Conversions() },
            previousPeriod = new WB.NmReport.PreviousPeriod { conversions = new WB.NmReport.Conversions() },
            periodComparison = new WB.NmReport.PeriodComparison { conversions = new WB.NmReport.Conversions() },
        },
    };

    private static DailyDeliveryItemModel DailyDelivery(string status, DateTime updateTime, params int[] skus) => new()
    {
        store_id = "store",
        posting_number = "1-1",
        status = status,
        update_time = updateTime,
        products = skus.Select(sku => new DailyProduct { sku = sku }).ToList(),
        analytics_data = new DailyAnalyticsData(),
        financial_data = new DailyFinancialData(),
    };

    private static async Task RunOzonStocks(TestDatabase database, DateTimeOffset now, int freeToSell, string? page = null)
    {
        page ??= TwoStocks.Replace("\"free_to_sell_amount\":5", $"\"free_to_sell_amount\":{freeToSell}").Replace("\"free_to_sell_amount\":7", $"\"free_to_sell_amount\":{freeToSell}");
        StubHttpMessageHandler handler = new(body => body.Contains("\"offset\":0") ? page : """{"result":{"rows":[]}}""");
        await using OzonContext context = database.Ozon();
        StockCommand command = new(new OzonApiClient(handler.CreateClient("https://api-seller.ozon.ru/")), context,
            NullLogger<StockCommand>.Instance, new AdditionalInfo("store", "", new FixedTimeProvider(now)));
        await command.Execute(Token);
    }

    private static async Task RunDailyDeliveries(TestDatabase database, string status)
    {
        string posting = $$$"""{"posting_number":"1-1","status":"{{{status}}}","products":[{"sku":11},{"sku":12}],"analytics_data":{},"financial_data":{"products":[]}}""";
        string page = $$"""{"result":[{{posting}},{{posting}}]}""";
        StubHttpMessageHandler handler = new(body => body.Contains("\"offset\":0") ? page : """{"result":[]}""");
        await using OzonContext context = database.Ozon();
        DailyDeliveryCommand command = new(new OzonApiClient(handler.CreateClient("https://api-seller.ozon.ru/")), context,
            NullLogger<DailyDeliveryCommand>.Instance, new AdditionalInfo("store", "", new FixedTimeProvider(Morning)), new RunStart(new FixedTimeProvider(Morning)));
        await command.Execute(Token);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class RequestStubClientFactory(Func<HttpRequestMessage, string, string> respond) : IHttpClientFactory
    {
        private readonly Func<HttpRequestMessage, string, string> _respond = respond;
        private int _requests;

        public int Requests => _requests;

        public HttpClient CreateClient(string name) => new(new Handler(this)) { BaseAddress = new Uri("https://example.test/") };

        private sealed class Handler(RequestStubClientFactory owner) : HttpMessageHandler
        {
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Interlocked.Increment(ref owner._requests);
                string body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
                return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
                {
                    Content = new StringContent(owner._respond(request, body), System.Text.Encoding.UTF8, "application/json"),
                };
            }
        }
    }

    private sealed class StubHttpClientFactory(Func<StubHttpMessageHandler> handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => handler().CreateClient(name == WbApiClient.WbApiClientFactory.HttpClientName
            ? "https://statistics-api.wildberries.ru/"
            : "https://api-seller.ozon.ru/");
    }
}
