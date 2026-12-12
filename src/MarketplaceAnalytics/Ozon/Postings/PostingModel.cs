using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MarketplaceAnalytics.Ozon.Postings;

[Table("ozon_posting_main")]
public class PostingModel : IAdditionalModelInfo
{
    public string order_id { get; set; } = "";
    public string posting_id { get; set; } = "";
    public DateTime start_processing_date { get; set; }
    public DateTime shipment_date { get; set; }
    public string status { get; set; } = "";
    public DateTime delivery_date { get; set; }
    public DateTime delivery_start_date { get; set; }
    public decimal sum { get; set; }
    public string send_currency { get; set; } = "";
    public string name { get; set; } = "";
    public long ozon_id { get; set; }
    public string article { get; set; } = "";
    public decimal final_sum { get; set; }
    public string item_currency { get; set; } = "";
    public decimal customer_price { get; set; }
    public string customer_currency { get; set; } = "";
    public int count { get; set; }
    public string delivery_price { get; set; } = "";
    public string related_deliveries { get; set; } = "";
    public string repurchase { get; set; } = "";
    public decimal price_before_sales { get; set; }
    public string sale_percent { get; set; } = "";
    public decimal sale_in_currency { get; set; }
    public string sale_name { get; set; } = "";
    public float weight { get; set; }
    
    [CsvNoRead]
    public DateTime update_time { get; set; }
    [Key]
    [CsvNoRead]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int id { get; set; }
    [CsvNoRead]
    public string store_id { get; set; } = string.Empty;
}