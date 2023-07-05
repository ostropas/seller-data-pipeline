using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics
{
    internal static class TableExistChecker
    {
        public static bool CheckTableExists<T>(this DbSet<T> set) where T : class
        {
            try
            {
                set.Count();
                return true;

            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
