using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB.Orders
{
    public class OrderModel : IAdditionalModelInfo
    {
        public DateTime date { get; set; }
        public DateTime lastChangeDate { get; set; }
        public string supplierArticle { get; set; } = string.Empty;
        public string techSize { get; set; } = string.Empty;
        public string barcode { get; set; } = string.Empty;
        public decimal totalPrice { get; set; }
        public double discountPercent { get; set; }
        public string warehouseName { get; set; } = string.Empty;
        public string? regionName { get; set; }
        public long incomeID { get; set; }
        public long odid { get; set; }
        public long nmId { get; set; }
        public string subject { get; set; } = string.Empty;
        public string category { get; set; } = string.Empty;
        public string brand { get; set; } = string.Empty;
        public bool isCancel { get; set; }
        public DateTime? cancelDate { get; set; }
        public string gNumber { get; set; } = string.Empty;
        public string sticker { get; set; } = string.Empty;
        public string orderType { get; set; } = string.Empty;
        public DateTime update_time { get; set; }
        public double? spp { get; set; }
        public decimal? finishedPrice { get; set; }
        public decimal? priceWithDisc { get; set; }
        public string? countryName { get; set; }
        public string? oblastOkrugName { get; set; }
        public string? srid { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
        public string store_id { get; set; } = string.Empty;
    }
}
