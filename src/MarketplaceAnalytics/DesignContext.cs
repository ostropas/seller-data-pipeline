using MarketplaceAnalytics.Configurable;
using MarketplaceAnalytics.Ozon;
using MarketplaceAnalytics.WB;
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
            string connection = Environment.GetEnvironmentVariable("MARKETPLACE_DB_CONNECTION") ?? throw new InvalidOperationException("Set the MARKETPLACE_DB_CONNECTION environment variable before running dotnet ef.");

            var optionsBuilder = new DbContextOptionsBuilder<OzonContext>();
            optionsBuilder.UseNpgsql(connection).UseSnakeCaseNamingConvention();

            return new OzonContext(optionsBuilder.Options);
        }
    }

    public class WbContextFactory : IDesignTimeDbContextFactory<WbContext>
    {
        public WbContext CreateDbContext(string[] args)
        {
            string connection = Environment.GetEnvironmentVariable("MARKETPLACE_DB_CONNECTION") ?? throw new InvalidOperationException("Set the MARKETPLACE_DB_CONNECTION environment variable before running dotnet ef.");

            var optionsBuilder = new DbContextOptionsBuilder<WbContext>();
            optionsBuilder.UseNpgsql(connection).UseSnakeCaseNamingConvention();

            return new WbContext(optionsBuilder.Options);
        }
    }

    public class ConfigurableContextFactory : IDesignTimeDbContextFactory<ConfigurableContext>
    {
        public ConfigurableContext CreateDbContext(string[] args)
        {
            string connection = Environment.GetEnvironmentVariable("MARKETPLACE_DB_CONNECTION") ?? throw new InvalidOperationException("Set the MARKETPLACE_DB_CONNECTION environment variable before running dotnet ef.");

            var optionsBuilder = new DbContextOptionsBuilder<ConfigurableContext>();
            optionsBuilder.UseNpgsql(connection).UseSnakeCaseNamingConvention();

            return new ConfigurableContext(optionsBuilder.Options);
        }
    }
}
