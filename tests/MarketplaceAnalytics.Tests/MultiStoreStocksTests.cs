using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Configurable;
using MarketplaceAnalytics.Ozon.Stocks;
using Microsoft.EntityFrameworkCore;

namespace MarketplaceAnalytics.Tests;

public sealed class MultiStoreStocksTests
{
    [Fact]
    public async Task Ozon_stocks_arrive_as_the_multi_store_model_and_carry_the_store_group()
    {
        StubHttpMessageHandler handler = new("""{"result":{"rows":[{"sku":42,"warehouse_name":"Tver","free_to_sell_amount":5}]}}""");
        OzonApiClient client = new(handler.CreateClient("https://api-seller.ozon.ru/"));

        List<ConfigurableStockItemModel> stocks = await client.GetStocks<ConfigurableStockItemModel>(0, TestContext.Current.CancellationToken);
        AdditionalInfo info = new("store", "group", TimeProvider.System);
        info.AddAdditionalInfo(stocks);
        info.AddAdditionalGroupInfo(stocks);

        ConfigurableStockItemModel stock = Assert.Single(stocks);
        Assert.Equal(42, stock.sku);
        Assert.Equal(5, stock.free_to_sell_amount);
        Assert.Equal("group", stock.store_group);

        using ConfigurableContext context = CreateContext();
        context.OzonStocks.AddRange(stocks);
        Assert.Equal(EntityState.Added, context.Entry(stock).State);
    }

    [Fact]
    public async Task Wildberries_stocks_map_to_the_configuration_database_model()
    {
        StubHttpMessageHandler handler = new("""[{"nmId":7,"quantity":3,"warehouseName":"Koledino"}]""");
        WbApiClient client = new(handler.CreateClient("https://statistics-api.wildberries.ru/"));

        List<WB.Stocks.StockModel> stocks = await client.GetStocks(DateTime.UtcNow, 1, TestContext.Current.CancellationToken);
        new AdditionalInfo("store", "group", TimeProvider.System).AddAdditionalInfo(stocks);

        WB.Stocks.StockModel stock = Assert.Single(stocks);
        Assert.Equal(7, stock.nmId);
        Assert.Equal("store", stock.store_id);

        using ConfigurableContext context = CreateContext();
        context.WbStocks.AddRange(stocks);
        Assert.Equal(EntityState.Added, context.Entry(stock).State);
    }

    // Building the model and tracking entities needs no database connection.
    private static ConfigurableContext CreateContext() =>
        new(new DbContextOptionsBuilder<ConfigurableContext>()
            .UseNpgsql("Host=localhost;Database=configuration")
            .UseSnakeCaseNamingConvention()
            .Options);
}
