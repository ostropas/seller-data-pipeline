using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB.Sales
{
    public class SaleModel : IAdditionalModelInfo
    {
        public DateTime date { get; set; }
        public DateTime lastChangeDate { get; set; }
        public string supplierArticle { get; set; } = string.Empty;
        public string techSize { get; set; } = string.Empty;
        public string barcode { get; set; } = string.Empty;
        public decimal totalPrice { get; set; }
        public int discountPercent { get; set; }
        public bool isSupply { get; set; }
        public bool isRealization { get; set; }
        public int promoCodeDiscount { get; set; }
        public string warehouseName { get; set; } = string.Empty;
        public string countryName { get; set; } = string.Empty;
        public string oblastOkrugName { get; set; } = string.Empty;
        public string regionName { get; set; } = string.Empty;
        public int? incomeID { get; set; }
        public string saleID { get; set; } = string.Empty;
        public long odid { get; set; }
        public float spp { get; set; }
        public decimal forPay { get; set; }
        public decimal finishedPrice { get; set; }
        public decimal priceWithDisc { get; set; }
        public int nmId { get; set; }
        public string subject { get; set; } = string.Empty;
        public string category { get; set; } = string.Empty;
        public string brand { get; set; } = string.Empty;
        public int IsStorno { get; set; }
        public string gNumber { get; set; } = string.Empty;
        public string sticker { get; set; } = string.Empty;
        public string srid { get; set; } = string.Empty;
        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
        public string store_id { get; set; } = string.Empty;
    }
}
