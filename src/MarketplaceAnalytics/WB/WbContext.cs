using MarketplaceAnalytics.WB.Campaigns;
using MarketplaceAnalytics.WB.MpStatPrices;
using MarketplaceAnalytics.WB.NmReport;
using MarketplaceAnalytics.WB.Orders;
using MarketplaceAnalytics.WB.ReportDetail;
using MarketplaceAnalytics.WB.Sales;
using MarketplaceAnalytics.WB.Stocks;
using Microsoft.EntityFrameworkCore;

namespace MarketplaceAnalytics.WB
{
    public class WbContext : DbContext
    {
        private readonly object balanceLock = new object();
        public WbContext(DbContextOptions<WbContext> options) : base(options) {
        }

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
        public DbSet<CardModel> WbNmCards { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ReportModel>().HasIndex(row => new { row.store_id, row.rrd_id }).IsUnique();
            // A sale and its return share an srid; saleID tells them apart.
            modelBuilder.Entity<SaleModel>().HasIndex(row => new { row.store_id, row.saleID }).IsUnique();
            modelBuilder.Entity<OrderModel>().HasIndex(row => new { row.store_id, row.srid }).IsUnique();
            modelBuilder.Entity<StockModel>().HasIndex(row => new { row.store_id, row.barcode, row.warehouseName, row.snapshot_date }).IsUnique();
            modelBuilder.Entity<MpStatPricesModel>().HasIndex(row => new { row.store_id, row.seller, row.id, row.snapshot_date }).IsUnique();
            modelBuilder.Entity<CardModel>().HasIndex(row => new { row.store_id, row.nmID, row.snapshot_date }).IsUnique();
            modelBuilder.Entity<CampaignInfoModel>().HasIndex(row => new { row.store_id, row.advertId, row.snapshot_date }).IsUnique();

            // Every other child of a card already cascades; without these, deleting a card fails on its conversions.
            modelBuilder.Entity<Conversions>().HasOne(row => row.SelectedPeriod).WithOne(period => period.conversions)
                .HasForeignKey<Conversions>("selectedPeriod").OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Conversions>().HasOne(row => row.PreviousPeriod).WithOne(period => period.conversions)
                .HasForeignKey<Conversions>("previousPeriod").OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Conversions>().HasOne(row => row.PeriodComparison).WithOne(period => period.conversions)
                .HasForeignKey<Conversions>("periodComparison").OnDelete(DeleteBehavior.Cascade);
        }
    }
}
