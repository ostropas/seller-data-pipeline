using MarketplaceAnalytics.Ozon;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics
{
    public class OzonContextFactory : IDesignTimeDbContextFactory<OzonContext>
    {
        public OzonContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<OzonContext>();
            optionsBuilder.UseNpgsql().UseSnakeCaseNamingConvention();

            return new OzonContext(optionsBuilder.Options);
        }
    }
}
