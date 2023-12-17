using MarketplaceAnalytics.Ozon;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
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
            var builder = new ConfigurationBuilder()
                .AddJsonFile(args[0]);

            IConfigurationRoot Configuration = builder.Build();

            var optionsBuilder = new DbContextOptionsBuilder<OzonContext>();
            optionsBuilder.UseNpgsql(Configuration["OzonSettings:ConnectionString"]).UseSnakeCaseNamingConvention();

            return new OzonContext(optionsBuilder.Options);
        }
    }
}
