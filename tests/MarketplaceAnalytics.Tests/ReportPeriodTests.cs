using System.Text.Json;
using System.Web;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Configurable;
using MarketplaceAnalytics.Configurable.Tokens;
using MarketplaceAnalytics.Ozon;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.WB;
using MarketplaceAnalytics.WB.NmReport;
using MarketplaceAnalytics.WB.ReportDetail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarketplaceAnalytics.Tests;

// Every request takes a minute of the test clock, so a run that starts just before midnight UTC ends on the next day.
public sealed class ReportPeriodTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // A Tuesday: the day the weekly Wildberries report runs.
    private static readonly DateTimeOffset JustBeforeMidnight = new(2026, 12, 8, 23, 59, 30, TimeSpan.Zero);

    private static readonly DateOnly NextDay = new(2026, 12, 9);

    [Fact]
    public async Task Wildberries_report_asks_for_one_period_on_every_page_of_a_run_that_crosses_midnight()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using WbContext context = database.Wb();
        await TestDatabase.MigrateTo(context);
        MovingClock clock = new(JustBeforeMidnight);
        int page = 0;
        StubHttpMessageHandler handler = new(_ =>
        {
            clock.Advance(TimeSpan.FromMinutes(1));
            return ++page <= 2 ? $$"""[{"rrd_id":{{page}},"currency_name":"RUB"}]""" : "[]";
        });
        ReportDetailCommand command = new(new WbApiClient(handler.CreateClient("https://statistics-api.wildberries.ru/")), context,
            NullLogger<ReportDetailCommand>.Instance, new AdditionalInfo("store", "", clock), new RunStart(clock), clock);

        await command.Execute(Token);

        Assert.Equal(NextDay, clock.Today);
        Assert.Equal(
            Enumerable.Repeat(("2026-11-30", "2026-12-08"), 3),
            handler.RequestUris.Select(uri => HttpUtility.ParseQueryString(uri.Query)).Select(query => (query["dateFrom"]!, query["dateTo"]!)));
        Assert.Equal(2, await context.WbReports.CountAsync(Token));
    }

    [Fact]
    public async Task Ozon_deliveries_ask_for_one_period_on_every_page_of_a_run_that_crosses_midnight()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using OzonContext context = database.Ozon();
        await TestDatabase.MigrateTo(context);
        MovingClock clock = new(JustBeforeMidnight);
        StubHttpMessageHandler handler = new(body =>
        {
            clock.Advance(TimeSpan.FromMinutes(1));
            int offset = JsonDocument.Parse(body).RootElement.GetProperty("offset").GetInt32();
            return offset < 2 * OzonApiClient.PageSize
                ? $$"""{"result":[{"posting_number":"1-{{offset}}","status":"delivered"}]}"""
                : """{"result":[]}""";
        });
        DeliveryCommand command = new(new OzonApiClient(handler.CreateClient("https://api-seller.ozon.ru/")), context,
            NullLogger<DeliveryCommand>.Instance, new AdditionalInfo("store", "", clock), new RunStart(clock));

        await command.Execute(Token);

        Assert.Equal(NextDay, clock.Today);
        Assert.Equal(
            Enumerable.Repeat(("2026-10-09T00:00:00Z", "2026-12-08T00:00:00Z"), 3),
            handler.RequestBodies.Select(body => JsonDocument.Parse(body).RootElement.GetProperty("filter"))
                .Select(filter => (filter.GetProperty("since").GetString()!, filter.GetProperty("to").GetString()!)));
        Assert.Equal(2, await context.OzonDeliveryItems.CountAsync(Token));
    }

    [Fact]
    public async Task Nm_report_asks_for_one_period_on_every_page_of_a_run_that_crosses_midnight()
    {
        MovingClock clock = new(JustBeforeMidnight);
        StubHttpMessageHandler handler = new(body =>
        {
            clock.Advance(TimeSpan.FromMinutes(1));
            bool isNextPage = JsonDocument.Parse(body).RootElement.GetProperty("page").GetInt32() < 3;
            return $$$"""{"error":false,"data":{"isNextPage":{{{(isNextPage ? "true" : "false")}}},"cards":[]}}""";
        });
        // No cards, so nothing is saved and no database is reached.
        WbContext context = new(new DbContextOptionsBuilder<WbContext>().UseNpgsql("Host=localhost;Database=marketplace").UseSnakeCaseNamingConvention().Options);
        NmCommand command = new(context, new WbSuppliersApiClient(handler.CreateClient("https://seller-analytics-api.wildberries.ru/")),
            new AdditionalInfo("store", "", clock), new RunStart(clock));

        await command.Execute(Token);

        Assert.Equal(NextDay, clock.Today);
        Assert.Equal(
            Enumerable.Repeat(("2026-12-07 00:00:00", "2026-12-08 00:00:00"), 3),
            handler.RequestBodies.Select(body => JsonDocument.Parse(body).RootElement.GetProperty("period"))
                .Select(period => (period.GetProperty("begin").GetString()!, period.GetProperty("end").GetString()!)));
    }

    [Fact]
    public async Task Wildberries_report_runs_when_the_run_started_on_tuesday_even_if_the_clock_has_moved_on()
    {
        MovingClock clock = new(JustBeforeMidnight);
        RunStart runStart = new(clock);
        clock.Advance(TimeSpan.FromMinutes(1));
        StubHttpMessageHandler handler = new("[]");
        WbContext context = new(new DbContextOptionsBuilder<WbContext>().UseNpgsql("Host=localhost;Database=marketplace").UseSnakeCaseNamingConvention().Options);
        ReportDetailCommand command = new(new WbApiClient(handler.CreateClient("https://statistics-api.wildberries.ru/")), context,
            NullLogger<ReportDetailCommand>.Instance, new AdditionalInfo("store", "", clock), runStart, clock);

        await command.Execute(Token);

        Assert.Equal(DayOfWeek.Wednesday, clock.Today.DayOfWeek);
        Assert.Single(handler.RequestUris);
    }

    [Fact]
    public async Task Multi_store_stocks_ask_every_store_for_one_period_in_a_run_that_crosses_midnight()
    {
        await using TestDatabase database = await TestDatabase.Create();
        await using (ConfigurableContext context = database.Configurable())
        {
            await TestDatabase.MigrateTo(context);
            context.WbTokens.AddRange(new WbTokensModel { Name = "wb-a", AuthKey = "a" }, new WbTokensModel { Name = "wb-b", AuthKey = "b" });
            await context.SaveChangesAsync(Token);
        }

        MovingClock clock = new(JustBeforeMidnight);
        StubHttpMessageHandler handler = new(_ =>
        {
            clock.Advance(TimeSpan.FromMinutes(1));
            return """[{"barcode":"b1","warehouseName":"Tula","quantity":3}]""";
        });
        StubHttpClientFactory clients = new(handler);
        await using (ConfigurableContext context = database.Configurable())
        {
            Program.ConfigurableExecutor executor = new(context, new WbApiClient.WbApiClientFactory(clients), new OzonApiClient.OzonApiClientFactory(clients),
                NullLogger<Program.ConfigurableExecutor>.Instance, clock, new RunStart(clock));

            Assert.Equal(RunResult.Succeeded, await executor.ExecuteCommands([], Token));
        }

        Assert.Equal(NextDay, clock.Today);
        Assert.Equal(
            Enumerable.Repeat(("2026-12-07T00:00:00Z", "2026-12-08T23:59:30Z"), 2),
            handler.RequestUris.Select(uri => HttpUtility.ParseQueryString(uri.Query)).Select(query => (query["dateFrom"]!, query["dateTo"]!)));
    }

    private sealed class StubHttpClientFactory(StubHttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => handler.CreateClient("https://statistics-api.wildberries.ru/");
    }

    private sealed class MovingClock(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset _now = start;

        public DateOnly Today => DateOnly.FromDateTime(_now.UtcDateTime);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;

        // Fires at once, so the pause between Wildberries report pages costs no real time.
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
