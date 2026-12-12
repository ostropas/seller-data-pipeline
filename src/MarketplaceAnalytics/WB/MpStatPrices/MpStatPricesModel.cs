using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB.MpStatPrices
{
    public class MpStatPricesResponse
    {
        // An error answer may come without data; the error flag is checked first.
        public List<MpStatPricesModel>? data { get; set; }
        public bool error { get; set; }
    }

    public class MpStatPricesModel : IAdditionalModelInfo, IDailySnapshot
    {
        public int id { get; set; }
        public string name { get; set; } = string.Empty;
        public string brand { get; set; } = string.Empty;
        public string seller { get; set; } = string.Empty;
        public int supplier_id { get; set; }
        public string color { get; set; } = string.Empty;
        public int balance { get; set; }
        public int balance_fbs { get; set; }
        public int comments { get; set; }
        public int rating { get; set; }
        public decimal final_price { get; set; }
        public decimal final_price_max { get; set; }
        public decimal final_price_min { get; set; }
        public decimal final_price_average { get; set; }
        public decimal final_price_median { get; set; }
        public int basic_sale { get; set; }
        public int basic_price { get; set; }
        public int promo_sale { get; set; }
        public int client_sale { get; set; }
        public int client_price { get; set; }
        public int start_price { get; set; }
        public int sales { get; set; }
        public double sales_per_day_average { get; set; }
        public int revenue { get; set; }
        public int revenue_potential { get; set; }
        public decimal revenue_average { get; set; }
        public int lost_profit { get; set; }
        public double lost_profit_percent { get; set; }
        public int days_in_stock { get; set; }
        public int days_with_sales { get; set; }
        public double average_if_in_stock { get; set; }
        public int is_fbs { get; set; }
        public int subject_id { get; set; }
        public string subject { get; set; } = string.Empty;
        public int purchase { get; set; }
        public int purchase_after_return { get; set; }
        public string country { get; set; } = string.Empty;
        public string gender { get; set; } = string.Empty;
        public string sku_first_date { get; set; } = string.Empty;
        public string firstcommentdate { get; set; } = string.Empty;
        public int picscount { get; set; }
        public int has3d { get; set; }
        public int hasvideo { get; set; }
        public double commentsvaluation { get; set; }
        public int cardratingval { get; set; }
        public int categories_last_count { get; set; }
        public string category { get; set; } = string.Empty;
        public int category_position { get; set; }

        public DateTime update_time { get; set; }
        public DateOnly snapshot_date { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int internal_id { get; set; }
        public string store_id { get; set; } = string.Empty;
    }
}
