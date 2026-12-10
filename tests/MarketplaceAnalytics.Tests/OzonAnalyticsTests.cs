using System.Text.Json;
using System.Text.Json.Nodes;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.Ozon.Analytics;

namespace MarketplaceAnalytics.Tests;

public sealed class OzonAnalyticsTests
{
    private static readonly DateTime Today = new(2026, 12, 10);
    private const string Yesterday = "2026-12-09";
    private const string TodayText = "2026-12-10";

    private static readonly string[] AllMetrics =
    [
        "hits_view_search", "hits_view_pdp", "hits_view", "hits_tocart_search", "hits_tocart_pdp", "hits_tocart",
        "session_view_search", "session_view_pdp", "session_view", "conv_tocart_search", "conv_tocart_pdp", "conv_tocart",
        "revenue", "returns", "cancellations", "ordered_units", "position_category",
    ];

    [Fact]
    public async Task Keeps_yesterdays_metrics_when_ozon_also_returns_todays_partial_day()
    {
        OzonApiClient client = FakeOzon(("1", Yesterday), ("1", TodayText));

        List<AnalyticsModel> rows = await AnalyticsCommand.LoadAnalytics(client, Today, TestContext.Current.CancellationToken);

        AnalyticsModel row = Assert.Single(rows);
        Assert.Equal(Yesterday, row.ozon_date);
        Assert.Equal(ValueOf("hits_view", Yesterday), row.hits_view);
        Assert.Equal(RevenueOf(Yesterday), row.revenue);
        Assert.Equal(ValueOf("ordered_units", Yesterday), row.ordered_units);
        Assert.Equal(ValueOf("position_category", Yesterday), row.position_category);
    }

    [Fact]
    public async Task Fills_both_metric_batches_for_every_product()
    {
        OzonApiClient client = FakeOzon(("1", TodayText), ("1", Yesterday), ("2", Yesterday));

        List<AnalyticsModel> rows = await AnalyticsCommand.LoadAnalytics(client, Today, TestContext.Current.CancellationToken);

        Assert.Equal(["1", "2"], rows.Select(row => row.ozon_id).Order());
        Assert.All(rows, row =>
        {
            Assert.Equal(ValueOf("conv_tocart", Yesterday), row.conv_tocart);
            Assert.Equal(ValueOf("returns", Yesterday), row.returns);
        });
    }

    [Fact]
    public async Task Fails_when_ozon_returns_the_same_product_and_day_twice()
    {
        OzonApiClient client = FakeOzon(("1", Yesterday), ("1", Yesterday));

        InvalidOperationException e = await Assert.ThrowsAsync<InvalidOperationException>(
            () => AnalyticsCommand.LoadAnalytics(client, Today, TestContext.Current.CancellationToken));

        Assert.Contains("sku 1 for 2026-12-09 more than once", e.Message);
    }

    [Fact]
    public async Task Skips_second_batch_rows_for_products_the_first_batch_did_not_return()
    {
        OzonApiClient client = FakeOzon(
            firstBatch: [("1", Yesterday)],
            secondBatch: [("1", Yesterday), ("2", Yesterday)]);

        List<AnalyticsModel> rows = await AnalyticsCommand.LoadAnalytics(client, Today, TestContext.Current.CancellationToken);

        AnalyticsModel row = Assert.Single(rows);
        Assert.Equal("1", row.ozon_id);
        Assert.Equal(RevenueOf(Yesterday), row.revenue);
    }

    // Each value encodes its metric and day, so a value written into the wrong row is visible.
    private static float ValueOf(string metric, string day) => (day == Yesterday ? 1000 : 9000) + Array.IndexOf(AllMetrics, metric);

    // Beyond what a float holds, so revenue read through float would lose the kopecks.
    private static decimal RevenueOf(string day) => day == Yesterday ? 12345678.91m : 98765432.19m;

    private static OzonApiClient FakeOzon(params (string Sku, string Day)[] rows) => FakeOzon(rows, rows);

    private static OzonApiClient FakeOzon((string Sku, string Day)[] firstBatch, (string Sku, string Day)[] secondBatch)
    {
        StubHttpMessageHandler handler = new(body =>
        {
            JsonElement request = JsonDocument.Parse(body).RootElement;
            Assert.Equal(Yesterday, request.GetProperty("date_from").GetString());
            Assert.Equal(TodayText, request.GetProperty("date_to").GetString());
            string[] metrics = request.GetProperty("metrics").EnumerateArray().Select(metric => metric.GetString()!).ToArray();
            (string Sku, string Day)[] rows = metrics.Contains("revenue") ? secondBatch : firstBatch;

            JsonArray data = [];
            if (request.GetProperty("offset").GetInt32() == 0)
            {
                foreach ((string sku, string day) in rows)
                {
                    data.Add(new JsonObject
                    {
                        ["dimensions"] = new JsonArray(new JsonObject { ["id"] = sku, ["name"] = $"Product {sku}" }, new JsonObject { ["id"] = day }),
                        ["metrics"] = new JsonArray(metrics.Select(metric => metric == "revenue" ? (JsonNode)RevenueOf(day) : ValueOf(metric, day)).ToArray()),
                    });
                }
            }

            return new JsonObject { ["result"] = new JsonObject { ["data"] = data } }.ToJsonString();
        });
        return new OzonApiClient(handler.CreateClient("https://api-seller.ozon.ru/"));
    }
}
