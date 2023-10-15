using MarketplaceAnalytics.WB.Campaigns;
using MarketplaceAnalytics.WB.MpStatPrices;
using MarketplaceAnalytics.WB.Orders;
using MarketplaceAnalytics.WB.ReportDetail;
using MarketplaceAnalytics.WB.Sales;
using MarketplaceAnalytics.WB.Stocks;
using Microsoft.EntityFrameworkCore;

namespace MarketplaceAnalytics.WB
{
    internal class WbContext : DbContext
    {
        private readonly object balanceLock = new object();
        private string _dbConnectionString;
        public WbContext(string connectionString) {
            _dbConnectionString = connectionString;
            Database.EnsureCreated();
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseNpgsql(_dbConnectionString).
            UseSnakeCaseNamingConvention();

        public void ExecuteOperation(Action task)
        {
            lock (balanceLock)
            {
                task.Invoke();
            }
        }

        public DbSet<StockModel> WbStocks { get; set; }
        public DbSet<SaleModel> WbSales { get; set; }
        public DbSet<ReportModel> WbReports { get; set; }
        public DbSet<OrderModel> WbOrders{ get; set; }
        public DbSet<MpStatPricesModel> WbMpStatPrices{ get; set; }
        public DbSet<CampaignInfoModel> WbCampaigns { get; set; }
    }
}
