using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Delivery
{
    [Table("ozon_products")]
    public class Product
    {
        public int sku { get; set; }
        public string name { get; set; }
        public int quantity { get; set; }
        public string offer_id { get; set; }
        public string price { get; set; }
        public string currency_code { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
        [ForeignKey("Delivery")]
        public long delivery_id { get; set; }
        public virtual DeliveryItemModel Delivery { get; set; }
    }

    public class DeliveryModel
    {
        public List<DeliveryItemModel> result { get; set; }
    }

    [Table("ozon_delivery_analytics_data")]
    public class AnalyticsData
    {
        public string region { get; set; }
        public string city { get; set; }
        public string delivery_type { get; set; }
        public bool is_premium { get; set; }
        public string payment_type_group_name { get; set; }
        public long warehouse_id { get; set; }
        public string warehouse_name { get; set; }
        public bool is_legal { get; set; }

        [ForeignKey("Delivery")]
        public long delivery_id { get; set; }
        public virtual DeliveryItemModel Delivery { get; set; }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
    }

    public class DeliveryItemModel
    {
        public ulong order_id { get; set; }
        public string order_number { get; set; }
        public string posting_number { get; set; }
        public string status { get; set; }
        public int cancel_reason_id { get; set; }
        public DateTime created_at { get; set; }
        public DateTime in_process_at { get; set; }
        public List<Product> products { get; set; }
        public AnalyticsData analytics_data { get; set; }

        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
    }
}
