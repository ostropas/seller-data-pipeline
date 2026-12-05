using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB.Stocks
{
    public class StockModel : IAdditionalModelInfo
    {
        public DateTime lastChangeDate { get; set; }
        public string supplierArticle { get; set; } = string.Empty;
        public string techSize { get; set; } = string.Empty;
        public string barcode { get; set; } = string.Empty;
        public int quantity { get; set; }
        public bool isSupply { get; set; }
        public bool isRealization { get; set; }
        public int quantityFull { get; set; }
        public string warehouseName { get; set; } = string.Empty;
        public int nmId { get; set; }
        public string subject { get; set; } = string.Empty;
        public string category { get; set; } = string.Empty;
        public int daysOnSite { get; set; }
        public string brand { get; set; } = string.Empty;
        public string SCCode { get; set; } = string.Empty;
        public int Price { get; set; }
        public int Discount { get; set; }
        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
        public string store_id { get; set; } = string.Empty;
    }

    public class ConfigurableStockItemModel : StockModel, IAdditionalModelGroupInfo
    {
        public string store_group { get; set; } = string.Empty;
    }
}
