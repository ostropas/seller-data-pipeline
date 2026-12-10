using System.Text.Json;
using System.Text.Json.Nodes;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.Ozon.Orders;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarketplaceAnalytics.Tests;

public sealed class OzonSupplyOrderPagingTests
{
    [Fact]
    public async Task Reads_every_supply_order_once_when_the_last_page_is_partial()
    {
        OzonApiClient client = FakeOzon(totalOrders: 250, out _);

        List<OrderModel> orders = await OrderCommand.LoadOrders(client, TestContext.Current.CancellationToken);

        Assert.Equal(Enumerable.Range(1, 250).Select(id => (long)id), orders.Select(order => order.supply_order_id));
    }

    [Fact]
    public async Task Keeps_the_page_size_the_same_on_every_request()
    {
        OzonApiClient client = FakeOzon(totalOrders: 250, out StubHttpMessageHandler handler);

        await OrderCommand.LoadOrders(client, TestContext.Current.CancellationToken);

        Assert.Equal([(1, 100), (2, 100), (3, 100)], handler.RequestBodies.Select(PageOf));
    }

    [Fact]
    public async Task Reads_every_item_of_a_supply_order_once_when_the_last_page_is_partial()
    {
        StubHttpMessageHandler handler = new(body =>
        {
            Assert.Equal(7, JsonDocument.Parse(body).RootElement.GetProperty("supply_order_id").GetInt64());
            (int page, int pageSize) = PageOf(body);
            JsonArray items = new(Slice(130, page, pageSize).Select(sku => (JsonNode)new JsonObject { ["sku"] = sku }).ToArray());
            return new JsonObject { ["items"] = items, ["total_items_count"] = 130 }.ToJsonString();
        });
        OzonApiClient client = new(handler.CreateClient("https://api-seller.ozon.ru/"), NullLogger<OzonApiClient>.Instance);

        List<OrderItem> items = await OrderCommand.LoadOrderItems(client, supplyOrderId: 7, TestContext.Current.CancellationToken);

        Assert.Equal(Enumerable.Range(1, 130).Select(sku => (long)sku), items.Select(item => item.sku));
    }

    [Fact]
    public async Task Fails_when_ozon_returns_an_empty_page_before_the_total_is_reached()
    {
        StubHttpMessageHandler handler = new("""{"supply_orders":[],"total_supply_orders_count":10}""");
        OzonApiClient client = new(handler.CreateClient("https://api-seller.ozon.ru/"), NullLogger<OzonApiClient>.Instance);

        InvalidOperationException e = await Assert.ThrowsAsync<InvalidOperationException>(
            () => OrderCommand.LoadOrders(client, TestContext.Current.CancellationToken));

        Assert.Contains("empty page 1", e.Message);
    }

    [Fact]
    public async Task Fails_when_ozon_returns_rows_without_a_total_count()
    {
        StubHttpMessageHandler handler = new("""{"supply_orders":[{"supply_order_id":1}]}""");
        OzonApiClient client = new(handler.CreateClient("https://api-seller.ozon.ru/"), NullLogger<OzonApiClient>.Instance);

        InvalidOperationException e = await Assert.ThrowsAsync<InvalidOperationException>(
            () => OrderCommand.LoadOrders(client, TestContext.Current.CancellationToken));

        Assert.Contains("without a total count", e.Message);
    }

    [Fact]
    public async Task Treats_a_null_item_list_as_an_empty_page_and_names_the_supply_order()
    {
        StubHttpMessageHandler handler = new("""{"items":null,"total_items_count":5}""");
        OzonApiClient client = new(handler.CreateClient("https://api-seller.ozon.ru/"), NullLogger<OzonApiClient>.Instance);

        InvalidOperationException e = await Assert.ThrowsAsync<InvalidOperationException>(
            () => OrderCommand.LoadOrderItems(client, supplyOrderId: 7, TestContext.Current.CancellationToken));

        Assert.Contains("supply order 7", e.Message);
        Assert.Contains("empty page 1", e.Message);
    }

    [Fact]
    public async Task Fails_instead_of_stopping_silently_at_the_page_limit()
    {
        OzonApiClient client = FakeOzon(totalOrders: 1_000_000, out StubHttpMessageHandler handler);

        InvalidOperationException e = await Assert.ThrowsAsync<InvalidOperationException>(
            () => OrderCommand.LoadOrders(client, TestContext.Current.CancellationToken));

        Assert.Contains("more than 100 pages", e.Message);
        Assert.Equal(100, handler.RequestBodies.Count);
    }

    private static OzonApiClient FakeOzon(int totalOrders, out StubHttpMessageHandler handler)
    {
        handler = new StubHttpMessageHandler(body =>
        {
            (int page, int pageSize) = PageOf(body);
            JsonArray orders = new(Slice(totalOrders, page, pageSize).Select(id => (JsonNode)new JsonObject { ["supply_order_id"] = id }).ToArray());
            return new JsonObject { ["supply_orders"] = orders, ["total_supply_orders_count"] = totalOrders }.ToJsonString();
        });
        return new OzonApiClient(handler.CreateClient("https://api-seller.ozon.ru/"), NullLogger<OzonApiClient>.Instance);
    }

    // Page-based paging as Ozon does it: page N of size S starts after (N - 1) * S rows.
    private static IEnumerable<int> Slice(int total, int page, int pageSize) =>
        Enumerable.Range(1, total).Skip((page - 1) * pageSize).Take(pageSize);

    private static (int Page, int PageSize) PageOf(string body)
    {
        JsonElement request = JsonDocument.Parse(body).RootElement;
        return (request.GetProperty("page").GetInt32(), request.GetProperty("page_size").GetInt32());
    }
}
