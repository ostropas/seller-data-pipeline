using MarketplaceAnalytics.Ozon.Analytics;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Stocks;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon
{
    internal class OzonContext : DbContext
    {
        private string _dbConnectionString;
        public OzonContext(string connectionString) {
            _dbConnectionString = connectionString;
            Database.Migrate();
            Database.EnsureCreated();
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseNpgsql(_dbConnectionString).UseSnakeCaseNamingConvention();

        public DbSet<StockItemModel> OzonStocks { get; set; }
        public DbSet<DeliveryItemModel> OzonDeliveryItems { get; set; }
        public DbSet<DailyDeliveryItemModel> OzonDailyDeliveryItems { get; set; }
        public DbSet<AnalyticsModel> OzonAnalytics { get; set; }
    }
}
