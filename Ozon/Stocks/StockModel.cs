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

    internal class StockFileModel
    {
        public string Article { get; set; }
        public string OzonProductId { get;set; }
        public string SkuId { get; set; }
        public string Name { get; set; }
        public long BarCode { get; set; }
        public string Status { get; set; }
        public string IsVisible { get; set; }
        public string CreateDate { get; set; }
        public string AvailableOzonCount { get;set; }
        public string ReservedCount { get;set; }
    }
}
