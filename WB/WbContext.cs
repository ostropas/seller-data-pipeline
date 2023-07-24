using MarketplaceAnalytics.WB.ReportDetail;
using MarketplaceAnalytics.WB.Sales;
using MarketplaceAnalytics.WB.Stocks;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
    }
}
