using MarketplaceAnalytics.ApiClients;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Ozon;
using MarketplaceAnalytics.Ozon.Stocks;
using MarketplaceAnalytics.WB;
using MarketplaceAnalytics.WB.NmReport;
using MarketplaceAnalytics.WB.ReportDetail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;

namespace MarketplaceAnalytics.Tests;

public sealed class PagingLimitTests
{
    [Fact]
    public async Task Reads_offset_pages_until_an_empty_one()
    {
        List<int> offsets = [];

        List<int> rows = await OffsetPaging.ReadAll(
            offset =>
            {
                offsets.Add(offset);
                return Task.FromResult(offset < 2000 ? new List<int> { offset } : []);
            },
            1000, "test", TestContext.Current.CancellationToken);

        Assert.Equal([0, 1000], rows);
        Assert.Equal([0, 1000, 2000], offsets);
    }

    [Fact]
    public async Task Reads_exactly_the_page_limit_without_failing()
    {
        List<int> rows = await OffsetPaging.ReadAll(
            offset => Task.FromResult(offset < OffsetPaging.MaxPages * 10 ? new List<int> { offset } : []),
            10, "test", TestContext.Current.CancellationToken);

        Assert.Equal(OffsetPaging.MaxPages, rows.Count);
    }

    [Fact]
    public async Task Fails_on_a_page_past_the_limit_instead_of_truncating()
    {
        int requests = 0;

        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() => OffsetPaging.ReadAll(
            offset =>
            {
                requests++;
                return Task.FromResult(new List<int> { offset });
            },
            1000, "Ozon v2/posting/fbo/list", TestContext.Current.CancellationToken));

        Assert.Equal("Ozon v2/posting/fbo/list has more than 100 pages of 1000 rows", error.Message);
        Assert.Equal(OffsetPaging.MaxPages + 1, requests);
    }

    [Fact]
    public async Task Fails_when_the_nm_report_still_has_a_next_page_at_the_limit()
    {
        StubHttpMessageHandler handler = new("""{"error":false,"data":{"isNextPage":true,"cards":[]}}""");
        NmCommand command = new(UnreachableDatabase(), new WbSuppliersApiClient(handler.CreateClient("https://seller-analytics-api.wildberries.ru/")),
            new AdditionalInfo("store", "", TimeProvider.System), new RunStart(TimeProvider.System));

        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() => command.Execute(TestContext.Current.CancellationToken));

        Assert.Equal("Wildberries api/v2/nm-report/detail has more than 200 pages", error.Message);
        Assert.Equal(NmCommand.MaxPages, handler.RequestBodies.Count);
    }

    [Fact]
    public async Task Reads_exactly_200_nm_report_pages_without_failing()
    {
        StubHttpMessageHandler handler = new(body =>
        {
            bool isNextPage = JsonDocument.Parse(body).RootElement.GetProperty("page").GetInt32() < NmCommand.MaxPages;
            return $$$"""{"error":false,"data":{"isNextPage":{{{(isNextPage ? "true" : "false")}}},"cards":[]}}""";
        });
        NmCommand command = new(UnreachableDatabase(), new WbSuppliersApiClient(handler.CreateClient("https://seller-analytics-api.wildberries.ru/")),
            new AdditionalInfo("store", "", TimeProvider.System), new RunStart(TimeProvider.System));

        await command.Execute(TestContext.Current.CancellationToken);

        Assert.Equal(NmCommand.MaxPages, handler.RequestBodies.Count);
    }

    [Fact]
    public async Task Pages_ozon_stocks_by_the_page_size_the_client_requests()
    {
        StubHttpMessageHandler handler = new("""{"result":{"rows":[{"sku":1}]}}""");
        StockCommand command = new(new OzonApiClient(handler.CreateClient("https://api-seller.ozon.ru/")), UnreachableOzonDatabase(),
            NullLogger<StockCommand>.Instance, new AdditionalInfo("store", "", TimeProvider.System));

        await Assert.ThrowsAsync<InvalidOperationException>(() => command.Execute(TestContext.Current.CancellationToken));

        List<JsonElement> requests = handler.RequestBodies.Select(body => JsonDocument.Parse(body).RootElement).ToList();
        Assert.All(requests, request => Assert.Equal(OzonApiClient.PageSize, request.GetProperty("limit").GetInt32()));
        Assert.Equal(Enumerable.Range(0, OffsetPaging.MaxPages + 1).Select(page => page * OzonApiClient.PageSize),
            requests.Select(request => request.GetProperty("offset").GetInt32()));
    }

    [Fact]
    public async Task Fails_when_the_wildberries_report_has_rows_past_the_limit()
    {
        int rrdId = 0;
        StubHttpMessageHandler handler = new(_ => $$"""[{"rrd_id":{{++rrdId}}}]""");
        ReportDetailCommand command = ReportCommand(handler, Tuesday);

        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() => command.Execute(TestContext.Current.CancellationToken));

        Assert.Equal("Wildberries api/v5/supplier/reportDetailByPeriod has more than 100 pages", error.Message);
        Assert.Equal(ReportDetailCommand.MaxPages + 1, handler.RequestBodies.Count);
    }

    [Fact]
    public async Task Requests_the_wildberries_report_on_tuesdays_only()
    {
        StubHttpMessageHandler handler = new("[]");

        await ReportCommand(handler, Tuesday.AddDays(1)).Execute(TestContext.Current.CancellationToken);

        Assert.Empty(handler.RequestBodies);
    }

    private static readonly DateTimeOffset Tuesday = new(2026, 12, 8, 6, 0, 0, TimeSpan.Zero);

    private static ReportDetailCommand ReportCommand(StubHttpMessageHandler handler, DateTimeOffset now) =>
        new(new WbApiClient(handler.CreateClient("https://statistics-api.wildberries.ru/")), UnreachableDatabase(),
            NullLogger<ReportDetailCommand>.Instance, new AdditionalInfo("store", "", TimeProvider.System), new RunStart(new InstantTimeProvider(now)), new InstantTimeProvider(now));

    // The limits fail before anything is saved, so no database is reached.
    private static OzonContext UnreachableOzonDatabase() =>
        new(new DbContextOptionsBuilder<OzonContext>().UseNpgsql("Host=localhost;Database=marketplace").UseSnakeCaseNamingConvention().Options);

    private static WbContext UnreachableDatabase() =>
        new(new DbContextOptionsBuilder<WbContext>().UseNpgsql("Host=localhost;Database=marketplace").UseSnakeCaseNamingConvention().Options);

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
