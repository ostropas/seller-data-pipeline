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
        public string supplierArticle { get; set; }
        public string techSize { get; set; }
        public string barcode { get; set; }
        public double totalPrice { get; set; }
        public double discountPercent { get; set; }
        public string warehouseName { get; set; }
        public string? regionName { get; set; }
        public long incomeID { get; set; }
        public long odid { get; set; }
        public long nmId { get; set; }
        public string subject { get; set; }
        public string category { get; set; }
        public string brand { get; set; }
        public bool isCancel { get; set; }
        public DateTime? cancelDate { get; set; }
        public string gNumber { get; set; }
        public string sticker { get; set; }
        public string orderType { get; set; }
        public DateTime update_time { get; set; }
        public double? spp { get; set; }
        public double? finishedPrice { get; set; }
        public double? priceWithDisc { get; set; }
        public string? countryName { get; set; }
        public string? oblastOkrugName { get; set; }
        public string? srid { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
        public string store_id { get; set; }
    }
}
