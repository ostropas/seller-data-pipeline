using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Ozon;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.WB;
using MarketplaceAnalytics.WB.Campaigns;
using MarketplaceAnalytics.WB.NmReport;
using MarketplaceAnalytics.WB.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarketplaceAnalytics.Tests;

// Each command runs twice against PostgreSQL, the way a scheduler retry would, and must not duplicate anything.
public sealed class CommandRerunTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static readonly DateTimeOffset Morning = new(2026, 12, 10, 6, 0, 0, TimeSpan.Zero);

    private static readonly RunStart AtMorning = new(new FixedTimeProvider(Morning));

    private const string Period = """{"conversions":{"addToCartPercent":1,"cartToOrderPercent":2,"buyoutsPercent":3}}""";

    private static readonly string NmPage =
        $$$"""{"error":false,"data":{"isNextPage":false,"cards":[{"nmID":7,"vendorCode":"v","tags":[{"id":1,"name":"t"}],"object":{"id":1,"name":"o"},"statistics":{"selectedPeriod":{{{Period}}},"previousPeriod":{{{Period}}},"periodComparison":{{{Period}}}},"stocks":{}}]}}""";

    [Fact]
    public async Task Rerunning_the_nm_report_on_the_same_day_replaces_each_card_with_all_its_child_rows()
    {
        await using TestDatabase database = await Migrated();

        for (int run = 0; run < 2; run++)
        {
            await using WbContext context = database.Wb();
            StubHttpMessageHandler handler = new(NmPage);
            await new NmCommand(context, new WbSuppliersApiClient(handler.CreateClient("https://seller-analytics-api.wildberries.ru/")),
                new AdditionalInfo("store", "", new FixedTimeProvider(Morning)), AtMorning).Execute(Token);
        }

        await using WbContext check = database.Wb();
        Assert.Equal(1, await check.WbNmCards.CountAsync(Token));
        Assert.Equal(3, await check.Set<Conversions>().CountAsync(Token));
        Assert.Equal(1, await check.Set<Tag>().CountAsync(Token));
    }

    [Fact]
    public async Task Rerunning_campaigns_on_the_same_day_replaces_each_campaign_with_its_days()
    {
        await using TestDatabase database = await Migrated();

        for (int run = 0; run < 2; run++)
        {
            await using WbContext context = database.Wb();
            UrlStubHandler handler = new(uri => uri.AbsolutePath.EndsWith("/adverts")
                ? """[{"advertId":5}]"""
                : """{"advertId":5,"days":[{"date":"2026-12-09T00:00:00","apps":[{"appType":1,"nm":[{"nmId":7}]}]}],"boosterStats":[]}""");
            await new CampaignCommand(context, new WbAdvertApiClient(new HttpClient(handler) { BaseAddress = new Uri("https://advert-api.wildberries.ru/") }),
                new AdditionalInfo("store", "", new FixedTimeProvider(Morning)), AtMorning).Execute(Token);
        }

        await using WbContext check = database.Wb();
        Assert.Equal(1, await check.WbCampaigns.CountAsync(Token));
        Assert.Equal(1, await check.Set<Day>().CountAsync(Token));
        Assert.Equal(1, await check.Set<WB.Campaigns.Nm>().CountAsync(Token));
    }

    [Fact]
    public async Task Rerunning_sales_keeps_one_row_per_sale_and_return()
    {
        await using TestDatabase database = await Migrated();

        for (int run = 0; run < 2; run++)
        {
            await using WbContext context = database.Wb();
            StubHttpMessageHandler handler = new("""[{"srid":"s-1","saleID":"S1","totalPrice":10},{"srid":"s-1","saleID":"R1","totalPrice":-10}]""");
            await new SaleCommand(context, new WbApiClient(handler.CreateClient("https://statistics-api.wildberries.ru/")),
                new AdditionalInfo("store", "", new FixedTimeProvider(Morning)), AtMorning).Execute(Token);
        }

        await using WbContext check = database.Wb();
        Assert.Equal(["R1", "S1"], (await check.WbSales.AsNoTracking().Select(row => row.saleID).ToListAsync(Token)).Order());
    }

    [Fact]
    public async Task Rerunning_orders_updates_each_order_once()
    {
        await using TestDatabase database = await Migrated();

        foreach (string status in new[] { "false", "true" })
        {
            await using WbContext context = database.Wb();
            StubHttpMessageHandler handler = new($$"""[{"srid":"o-1","isCancel":{{status}}},{"srid":"o-1","isCancel":{{status}}}]""");
            await new WB.Orders.OrderCommand(context, new WbApiClient(handler.CreateClient("https://statistics-api.wildberries.ru/")),
                new AdditionalInfo("store", "", new FixedTimeProvider(Morning)), AtMorning).Execute(Token);
        }

        await using WbContext check = database.Wb();
        WB.Orders.OrderModel order = Assert.Single(await check.WbOrders.AsNoTracking().ToListAsync(Token));
        Assert.True(order.isCancel);
    }

    [Fact]
    public async Task Rerunning_wildberries_stocks_on_the_same_day_keeps_only_what_the_later_run_returned()
    {
        await using TestDatabase database = await Migrated();

        foreach (string page in new[]
                 {
                     """[{"barcode":"b1","warehouseName":"Tula","quantity":1},{"barcode":"b2","warehouseName":"Tula","quantity":2}]""",
                     """[{"barcode":"b1","warehouseName":"Tula","quantity":5}]""",
                 })
        {
            await using WbContext context = database.Wb();
            StubHttpMessageHandler handler = new(page);
            await new WB.Stocks.StockCommand(context, new WbApiClient(handler.CreateClient("https://statistics-api.wildberries.ru/")),
                new AdditionalInfo("store", "", new FixedTimeProvider(Morning)), AtMorning).Execute(Token);
        }

        await using WbContext check = database.Wb();
        WB.Stocks.StockModel stock = Assert.Single(await check.WbStocks.AsNoTracking().ToListAsync(Token));
        Assert.Equal(("b1", 5), (stock.barcode, stock.quantity));
    }

    [Fact]
    public async Task An_empty_stocks_response_leaves_the_days_snapshot_as_it_is()
    {
        await using TestDatabase database = await Migrated();

        foreach (string page in new[] { """[{"barcode":"b1","warehouseName":"Tula","quantity":1}]""", "[]" })
        {
            await using WbContext context = database.Wb();
            StubHttpMessageHandler handler = new(page);
            await new WB.Stocks.StockCommand(context, new WbApiClient(handler.CreateClient("https://statistics-api.wildberries.ru/")),
                new AdditionalInfo("store", "", new FixedTimeProvider(Morning)), AtMorning).Execute(Token);
        }

        await using WbContext check = database.Wb();
        Assert.Equal("b1", Assert.Single(await check.WbStocks.AsNoTracking().ToListAsync(Token)).barcode);
    }

    [Fact]
    public async Task Orders_with_an_empty_srid_are_all_kept_without_one()
    {
        await using TestDatabase database = await Migrated();
        await using (WbContext context = database.Wb())
        {
            StubHttpMessageHandler handler = new("""[{"srid":"","nmId":1},{"srid":"","nmId":2}]""");
            await new WB.Orders.OrderCommand(context, new WbApiClient(handler.CreateClient("https://statistics-api.wildberries.ru/")),
                new AdditionalInfo("store", "", new FixedTimeProvider(Morning)), AtMorning).Execute(Token);
        }

        await using WbContext check = database.Wb();
        Assert.Equal([(1L, null), (2L, null)],
            (await check.WbOrders.AsNoTracking().OrderBy(row => row.nmId).ToListAsync(Token)).Select(row => (row.nmId, row.srid)));
    }

    [Fact]
    public async Task Supply_orders_stored_without_a_store_are_updated_and_given_the_store()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (OzonContext context = database.Ozon())
        {
            await TestDatabase.MigrateTo(context);
            context.OzonSupplyOrders.Add(SupplyOrder(9, store: ""));
            await context.SaveChangesAsync(Token);
        }

        int itemRequests = await RunSupplyOrders(database);

        await using OzonContext check = database.Ozon();
        Ozon.Orders.OrderModel order = Assert.Single(await check.OzonSupplyOrders.AsNoTracking().ToListAsync(Token));
        Assert.Equal(("store", "COMPLETED"), (order.store_id, order.state));
        Assert.Equal(0, itemRequests);
    }

    [Fact]
    public async Task A_supply_order_the_store_already_has_leaves_its_copy_without_a_store_alone()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (OzonContext context = database.Ozon())
        {
            await TestDatabase.MigrateTo(context);
            context.OzonSupplyOrders.AddRange(SupplyOrder(9, store: ""), SupplyOrder(9, store: "store"));
            await context.SaveChangesAsync(Token);
        }

        await RunSupplyOrders(database);

        await using OzonContext check = database.Ozon();
        Assert.Equal([("", "DRAFT"), ("store", "COMPLETED")],
            (await check.OzonSupplyOrders.AsNoTracking().OrderBy(row => row.store_id).ToListAsync(Token)).Select(row => (row.store_id, row.state)));
    }

    [Fact]
    public async Task Deliveries_adopt_postings_without_a_store_prefer_the_stores_own_row_and_collapse_a_repeated_posting()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (OzonContext context = database.Ozon())
        {
            await TestDatabase.MigrateTo(context);
            context.OzonDeliveryItems.AddRange(StoredDelivery("1-1", ""), StoredDelivery("1-2", ""), StoredDelivery("1-2", "store"));
            await context.SaveChangesAsync(Token);
        }

        const string page = """{"result":[{"posting_number":"1-1","status":"delivered"},{"posting_number":"1-2","status":"delivered"},{"posting_number":"1-3","status":"new"},{"posting_number":"1-3","status":"delivered"}]}""";
        StubHttpMessageHandler handler = new(body => body.Contains("\"offset\":0") ? page : """{"result":[]}""");
        await using (OzonContext context = database.Ozon())
        {
            await new DeliveryCommand(new OzonApiClient(handler.CreateClient("https://api-seller.ozon.ru/")), context,
                NullLogger<DeliveryCommand>.Instance, new AdditionalInfo("store", "", new FixedTimeProvider(Morning)), AtMorning).Execute(Token);
        }

        await using OzonContext check = database.Ozon();
        Assert.Equal([("1-1", "store", "delivered"), ("1-2", "", "awaiting"), ("1-2", "store", "delivered"), ("1-3", "store", "delivered")],
            (await check.OzonDeliveryItems.AsNoTracking().OrderBy(row => row.posting_number).ThenBy(row => row.store_id).ToListAsync(Token))
                .Select(row => (row.posting_number, row.store_id, row.status)));
    }

    private static DeliveryItemModel StoredDelivery(string postingNumber, string store) =>
        new() { posting_number = postingNumber, store_id = store, status = "awaiting", update_time = Morning.UtcDateTime.AddDays(-400) };

    private static Ozon.Orders.OrderModel SupplyOrder(long id, string store) =>
        new() { supply_order_id = id, state = "DRAFT", store_id = store, update_time = Morning.UtcDateTime.AddDays(-400) };

    private static async Task<int> RunSupplyOrders(TestDatabase database)
    {
        int itemRequests = 0;
        StubHttpMessageHandler handler = new(body =>
        {
            if (body.Contains("supply_order_id"))
            {
                Interlocked.Increment(ref itemRequests);
                return """{"items":[],"total_items_count":0}""";
            }

            return body.Contains("\"page\":1")
                ? """{"supply_orders":[{"supply_order_id":9,"state":"COMPLETED"}],"total_supply_orders_count":1}"""
                : """{"supply_orders":[],"total_supply_orders_count":1}""";
        });
        await using OzonContext context = database.Ozon();
        await new Ozon.Orders.OrderCommand(new OzonApiClient(handler.CreateClient("https://api-seller.ozon.ru/")), context,
            NullLogger<Ozon.Orders.OrderCommand>.Instance, new AdditionalInfo("store", "", new FixedTimeProvider(Morning))).Execute(Token);
        return itemRequests;
    }

    private static async Task<TestDatabase> Migrated()
    {
        TestDatabase database = await TestDatabase.Create();
        await using WbContext context = database.Wb();
        await TestDatabase.MigrateTo(context);
        return database;
    }

    private sealed class UrlStubHandler(Func<Uri, string> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(respond(request.RequestUri!), System.Text.Encoding.UTF8, "application/json"),
            });
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
