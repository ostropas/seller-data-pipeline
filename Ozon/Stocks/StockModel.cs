using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Stocks
{
    internal class StockModel
    {
        public string code { get; set; }
    }

    internal class StockResponse
    {
        public StockModel result { get; set; }
    }
}
