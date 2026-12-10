using MarketplaceAnalytics.Ozon.Analytics;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Orders;
using MarketplaceAnalytics.Ozon.Stocks;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using MarketplaceAnalytics.Ozon.Postings;

namespace MarketplaceAnalytics.Ozon
{
    public class OzonContext : DbContext
    {
        public OzonContext(DbContextOptions<OzonContext> options) : base(options) {}

        public DbSet<StockItemModel> OzonStocks { get; set; }
        public DbSet<DeliveryItemModel> OzonDeliveryItems { get; set; }
        public DbSet<DailyDeliveryItemModel> OzonDailyDeliveryItems { get; set; }
        public DbSet<AnalyticsModel> OzonAnalytics { get; set; }
        public DbSet<OrderModel> OzonSupplyOrders { get; set; }
        public DbSet<PostingModel> OzonPostings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AnalyticsModel>().HasIndex(row => new { row.store_id, row.ozon_id, row.ozon_date }).IsUnique();
            modelBuilder.Entity<PostingModel>().HasIndex(row => new { row.store_id, row.posting_id, row.ozon_id }).IsUnique();
            modelBuilder.Entity<StockItemModel>().HasIndex(row => new { row.store_id, row.sku, row.warehouse_name, row.snapshot_date }).IsUnique();
            modelBuilder.Entity<DeliveryItemModel>().HasIndex(row => new { row.store_id, row.posting_number }).IsUnique();
            modelBuilder.Entity<DailyDeliveryItemModel>().HasIndex(row => new { row.store_id, row.posting_number, row.snapshot_date }).IsUnique();
            modelBuilder.Entity<OrderModel>().HasIndex(row => new { row.store_id, row.supply_order_id }).IsUnique();
        }
    }
}
