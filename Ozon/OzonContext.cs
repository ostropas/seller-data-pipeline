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

namespace MarketplaceAnalytics.Ozon
{
    internal class OzonContext : DbContext
    {
        private readonly object balanceLock = new object();
        private string _dbConnectionString;

        public OzonContext(DbContextOptions<OzonContext> options) : base(options) {
        }

        public void ExecuteOperation(Action task)
        {
            lock (balanceLock)
            {
                task.Invoke();
            }
        }

        public DbSet<StockItemModel> OzonStocks { get; set; }
        public DbSet<DeliveryItemModel> OzonDeliveryItems { get; set; }
        public DbSet<DailyDeliveryItemModel> OzonDailyDeliveryItems { get; set; }
        public DbSet<AnalyticsModel> OzonAnalytics { get; set; }
        public DbSet<OrderModel> OzonSupplyOrders { get; set; }
    }
}
