using System.Text.Json;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.Ozon;
using MarketplaceAnalytics.Ozon.Postings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarketplaceAnalytics.Tests;

public sealed class PostingCommandTests
{
    // Ozon answers with a non-default code, so the command stops before it reads the report or touches the database.
    private const string ReportNotCreated = """{"code":5}""";

    [Fact]
    public async Task Requests_the_postings_report_for_the_last_three_months_in_utc()
    {
        StubHttpMessageHandler handler = new(ReportNotCreated);

        await CreateCommand(handler, new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero))
            .Execute(TestContext.Current.CancellationToken);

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

            await CreateCommand(handler, DateTimeOffset.UtcNow).Execute(TestContext.Current.CancellationToken);

            Assert.Single(handler.RequestBodies);
        }
        finally
        {
            File.Delete(leftover);
        }
    }

    private static PostingCommand CreateCommand(StubHttpMessageHandler handler, DateTimeOffset now)
    {
        OzonApiClient client = new(handler.CreateClient("https://api-seller.ozon.ru/"), NullLogger<OzonApiClient>.Instance);
        OzonContext context = new(new DbContextOptionsBuilder<OzonContext>()
            .UseNpgsql("Host=localhost;Database=marketplace")
            .UseSnakeCaseNamingConvention()
            .Options);
        return new PostingCommand(client, context, NullLogger<PostingCommand>.Instance, new AdditionalInfo("store", ""), new FixedTimeProvider(now));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
