using MarketplaceAnalytics.Ozon;
using MarketplaceAnalytics.Ozon.Delivery;
using Microsoft.EntityFrameworkCore;

namespace MarketplaceAnalytics.Tests;

public sealed class OzonDeliveryUpdateTests
{
    [Fact]
    public void Loads_stored_deliveries_together_with_their_financial_products()
    {
        using OzonContext context = new(new DbContextOptionsBuilder<OzonContext>()
            .UseNpgsql("Host=localhost;Database=marketplace")
            .UseSnakeCaseNamingConvention()
            .Options);

        string sql = DeliveryCommand.StoredDeliveries(context, "store", ["1-1", "1-2"]).ToQueryString();

        Assert.Contains("ozon_delivery_financial_data", sql);
        Assert.Contains("ozon_financial_product", sql);
        Assert.Contains("posting_number = ANY", sql);
        Assert.Contains("store_id = ''", sql);
    }

    [Fact]
    public void Updates_each_posting_of_a_split_order_on_its_own_row_and_adds_the_new_posting()
    {
        DeliveryItemModel storedA = Delivery("1-1", "awaiting_deliver", Product(5, payout: 100, commission: 10, percent: 10));
        DeliveryItemModel fromApiA = Delivery("1-1", "delivered", Product(5, payout: 110, commission: 11, percent: 10));
        DeliveryItemModel fromApiB = Delivery("1-2", "delivering", Product(5, payout: 50, commission: 5, percent: 10));

        List<DeliveryItemModel> newItems = DeliveryCommand.MergeIntoStored([fromApiA, fromApiB], [storedA]);

        Assert.Equal(110, Assert.Single(storedA.financial_data.products).payout);
        Assert.Equal("delivered", storedA.status);
        Assert.Same(fromApiB, Assert.Single(newItems));
    }

    [Fact]
    public void Updates_the_status_and_payouts_of_a_stored_delivery()
    {
        DeliveryItemModel stored = Delivery("1-1", "awaiting_deliver", Product(5, payout: 0, commission: 0, percent: 0));
        DeliveryItemModel fromApi = Delivery("1-1", "delivered", Product(5, payout: 1234.5m, commission: 150, percent: 12));

        DeliveryCommand.ApplyUpdate(stored, fromApi);

        FinancialProduct product = Assert.Single(stored.financial_data.products);
        Assert.Equal("delivered", stored.status);
        Assert.Equal(1234.5m, product.payout);
        Assert.Equal(150, product.commission_amount);
        Assert.Equal(12, product.commission_percent);
    }

    [Fact]
    public void Leaves_a_product_missing_from_the_response_unchanged()
    {
        DeliveryItemModel stored = Delivery("1-1", "awaiting_deliver", Product(5, payout: 100, commission: 10, percent: 10));
        DeliveryItemModel fromApi = Delivery("1-1", "delivered", Product(6, payout: 999, commission: 99, percent: 99));

        DeliveryCommand.ApplyUpdate(stored, fromApi);

        FinancialProduct product = Assert.Single(stored.financial_data.products);
        Assert.Equal(100, product.payout);
        Assert.Equal("delivered", stored.status);
    }

    private static DeliveryItemModel Delivery(string postingNumber, string status, FinancialProduct product) => new()
    {
        order_id = 1,
        posting_number = postingNumber,
        status = status,
        financial_data = new FinancialData { products = [product] },
    };

    private static FinancialProduct Product(long productId, decimal payout, decimal commission, long percent) => new()
    {
        product_id = productId,
        payout = payout,
        commission_amount = commission,
        commission_percent = percent,
    };
}
