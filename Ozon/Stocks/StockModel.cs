using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Stocks
{
    internal class StockModel
    {
        public List<StockItemModel> rows { get; set; }
    }

    internal class StockResponse
    {
        public StockModel result { get; set; }
    }

    internal class StockItemModel
    {
        public long sku { get; set; }
        public string warehouse_name { get;set; }
        public string item_code { get; set; }
        public string item_name { get; set; }
        public int promised_amount { get; set; }
        public int free_to_sell_amount { get; set; }
        public int reserved_amount { get; set; }
        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
    }
}
