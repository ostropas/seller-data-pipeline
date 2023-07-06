using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB.Stocks
{
    internal class StockModel
    {
        [Column("lastchangedate")]
        public DateTime lastChangeDate { get; set; }
        [Column("supplierarticle")]
        public string supplierArticle { get; set; }
        [Column("techsize")]
        public string techSize { get; set; }
        public string barcode { get; set; }
        public int quantity { get; set; }
        [Column("issupply")]
        public bool isSupply { get; set; }
        [Column("isrealization")]
        public bool isRealization { get; set; }
        [Column("quantityfull")]
        public int quantityFull { get; set; }
        [Column("warehousename")]
        public string warehouseName { get; set; }
        [Column("nmid")]
        public int nmId { get; set; }
        public string subject { get; set; }
        public string category { get; set; }
        [Column("daysonsite")]
        public int daysOnSite { get; set; }
        public string brand { get; set; }
        [Column("sccode")]
        public string SCCode { get; set; }
        [Column("price")]
        public int Price { get; set; }
        [Column("discount")]
        public int Discount { get; set; }
        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
    }
}
