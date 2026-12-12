using System.Text.Json;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.Ozon;
using MarketplaceAnalytics.Ozon.Postings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarketplaceAnalytics.Tests;

public sealed class PostingCommandTests
{
    // Ozon answers with an error code, so the command fails before it reads the report or touches the database.
    private const string ReportNotCreated = """{"code":5}""";

    [Fact]
    public async Task Requests_the_postings_report_for_the_last_three_months_in_utc()
    {
        StubHttpMessageHandler handler = new(ReportNotCreated);

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateCommand(handler, new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero))
            .Execute(TestContext.Current.CancellationToken));

        JsonElement filter = JsonDocument.Parse(Assert.Single(handler.RequestBodies)).RootElement.GetProperty("filter");
        Assert.Equal("2026-09-10T08:30:00Z", filter.GetProperty("processed_at_from").GetString());
        Assert.Equal("2026-12-10T08:30:00Z", filter.GetProperty("processed_at_to").GetString());
    }

    [Fact]
    public async Task Asks_ozon_for_the_report_even_when_a_report_csv_file_is_in_the_working_folder()
    {
        string leftover = Path.Combine(Directory.GetCurrentDirectory(), "report.csv");
        await File.WriteAllTextAsync(leftover, "stale", TestContext.Current.CancellationToken);
        try
        {
            StubHttpMessageHandler handler = new(ReportNotCreated);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => CreateCommand(handler, DateTimeOffset.UtcNow).Execute(TestContext.Current.CancellationToken));

            Assert.Single(handler.RequestBodies);
        }
        finally
        {
            File.Delete(leftover);
        }
    }

    [Fact]
    public async Task Fails_when_ozon_answers_the_report_request_with_an_error_code()
    {
        StubHttpMessageHandler handler = new(ReportNotCreated);

        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateCommand(handler, DateTimeOffset.UtcNow).Execute(TestContext.Current.CancellationToken));

        Assert.Equal("Ozon v1/report/postings/create answered with error code 5", error.Message);
    }

    [Fact]
    public async Task Fails_when_ozon_cannot_build_the_postings_report()
    {
        StubHttpMessageHandler handler = new(body => body.Contains("filter")
            ? """{"result":{"code":"R-1"}}"""
            : """{"result":{"error":"report_failed","file":""}}""");

        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateCommand(handler, DateTimeOffset.UtcNow).Execute(TestContext.Current.CancellationToken));

        Assert.Contains("R-1", error.Message);
        Assert.Contains("report_failed", error.Message);
    }

    [Fact]
    public async Task Waits_a_minute_between_checks_until_the_report_file_is_ready()
    {
        int checks = 0;
        StubHttpMessageHandler handler = new(_ => ++checks < 3
            ? """{"result":{"error":"","file":""}}"""
            : """{"result":{"error":"","file":"https://cdn.ozon.example/report.csv?signature=secret"}}""");
        FixedTimeProvider time = new(DateTimeOffset.UtcNow);

        Uri file = await CreateClient(handler).WaitForReportFile("R-1", time, TestContext.Current.CancellationToken);

        Assert.Equal("https://cdn.ozon.example/report.csv?signature=secret", file.ToString());
        Assert.Equal([TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1)], time.Delays);
    }

    [Fact]
    public async Task Fails_when_the_report_file_is_not_ready_after_ten_checks()
    {
        StubHttpMessageHandler handler = new("""{"result":{"error":"","file":""}}""");
        FixedTimeProvider time = new(DateTimeOffset.UtcNow);

        TimeoutException error = await Assert.ThrowsAsync<TimeoutException>(() => CreateClient(handler).WaitForReportFile("R-1", time, TestContext.Current.CancellationToken));

        Assert.Contains("R-1", error.Message);
        Assert.Equal(10, handler.RequestBodies.Count);
        Assert.Equal(9, time.Delays.Count);
    }

    private static OzonApiClient CreateClient(StubHttpMessageHandler handler) =>
        new(handler.CreateClient("https://api-seller.ozon.ru/"));

    private static PostingCommand CreateCommand(StubHttpMessageHandler handler, DateTimeOffset now)
    {
        OzonApiClient client = CreateClient(handler);
        OzonContext context = new(new DbContextOptionsBuilder<OzonContext>()
            .UseNpgsql("Host=localhost;Database=marketplace")
            .UseSnakeCaseNamingConvention()
            .Options);
        return new PostingCommand(client, context, NullLogger<PostingCommand>.Instance, new AdditionalInfo("store", "", TimeProvider.System),
            new RunStart(new FixedTimeProvider(now)), new FixedTimeProvider(now),
            new OzonReportFileClient(new HttpClient(handler)));
    }

    // Timers fire at once, so polling runs without real waits while the requested delays are recorded.
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public List<TimeSpan> Delays { get; } = [];

        public override DateTimeOffset GetUtcNow() => now;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Delays.Add(dueTime);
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
