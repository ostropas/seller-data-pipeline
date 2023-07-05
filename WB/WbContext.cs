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
        private string _dbConnectionString;
        public WbContext(string connectionString) {
            _dbConnectionString = connectionString;
            Database.EnsureCreated();
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseNpgsql(_dbConnectionString);

        public DbSet<StockModel> WbStocks { get; set; }
    }
}
