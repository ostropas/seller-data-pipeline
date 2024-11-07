using MarketplaceAnalytics.Configurable.Tokens;
using MarketplaceAnalytics.Ozon.Stocks;
using Microsoft.EntityFrameworkCore;

namespace MarketplaceAnalytics.Configurable
{
    public class ConfigurableContext : DbContext
    {
        public ConfigurableContext(DbContextOptions<ConfigurableContext> options) : base(options) { }

        public DbSet<OzonTokensModel> OzonTokens { get; set; }
        public DbSet<WbTokensModel> WbTokens { get; set; }
        public DbSet<ConfigurableStockItemModel> OzonStocks { get; set; }
        public DbSet<WB.Stocks.StockModel> WbStocks { get; set; }
    }
}
