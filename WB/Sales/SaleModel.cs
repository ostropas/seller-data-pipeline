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
        public string supplierArticle { get; set; }
        public string techSize { get; set; }
        public string barcode { get; set; }
        public float totalPrice { get; set; }
        public int discountPercent { get; set; }
        public bool isSupply { get; set; }
        public bool isRealization { get; set; }
        public int promoCodeDiscount { get; set; }
        public string warehouseName { get; set; }
        public string countryName { get; set; }
        public string oblastOkrugName { get; set; }
        public string regionName { get; set; }
        public int? incomeID { get; set; }
        public string saleID { get; set; }
        public long odid { get; set; }
        public float spp { get; set; }
        public float forPay { get; set; }
        public float finishedPrice { get; set; }
        public float priceWithDisc { get; set; }
        public int nmId { get; set; }
        public string subject { get; set; }
        public string category { get; set; }
        public string brand { get; set; }
        public int IsStorno { get; set; }
        public string gNumber { get; set; }
        public string sticker { get; set; }
        public string srid { get; set; }
        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
        public string store_id { get; set; }
    }
}
