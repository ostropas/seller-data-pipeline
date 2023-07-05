using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Stocks
{
    internal class StockRequestModel
    {
        public int limit { get; set; } = 1000;
        public int offset { get; set; }
        public string warehouse_type { get; set; } = "ALL";
    }
}
