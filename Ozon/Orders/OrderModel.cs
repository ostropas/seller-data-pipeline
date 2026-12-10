using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Orders
{
    public class OrderSupplyResponseModel
    {
        public bool has_next { get;set; }
        [JsonProperty(Required = Required.AllowNull)]
        public List<OrderModel> supply_orders { get; set; } = new();
        public int total_supply_orders_count { get; set; }
    }
    public class OrderSupplyItemResponseModel
    {
        public bool has_next { get;set; }
        [JsonProperty(Required = Required.AllowNull)]
        public List<OrderItem> items { get; set; } = new();
        public int total_items_count { get; set; }
    }

    public class OrderModel : IAdditionalModelInfo
    {
        public string created_at { get; set; } = string.Empty;
        public string preferred_supply_date_from { get; set; } = string.Empty;
        public string preferred_supply_date_to { get; set; } = string.Empty;
        public string state { get; set; } = string.Empty;
        public long supply_order_id { get; set; }
        public string supply_order_number { get; set; } = string.Empty;
        public SupplyWarehouse supply_warehouse { get; set; } = null!;
        public List<OrderItem> items { get; set; } = new();
        public long time_left_to_prepare_supply { get; set; }
        public long time_left_to_select_supply_variant { get; set; }
        public int total_items_count { get; set; }
        public int total_quantity { get; set; }

        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        public DateTime update_status_time { get; set; }
        public string store_id { get; set; } = string.Empty;
    }

    [Table("ozon_order_supply_warehouse")]
    public class SupplyWarehouse
    {
        public string address { get; set; } = string.Empty;
        public string name { get; set; } = string.Empty;
        public long warehouse_id { get; set; }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [ForeignKey("Order")]
        public long order_id { get; set; }
        public virtual OrderModel Order { get; set; } = null!;
    }

    [Table("ozon_order_supply_items")]
    public class OrderItem
    {
        public string icon_path { get; set; } = string.Empty;
        public string name { get; set; } = string.Empty;
        public string offer_id { get; set; } = string.Empty;
        public long quantity { get; set; }
        public long sku { get; set; }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [ForeignKey("Order")]
        public long order_id { get; set; }
        public virtual OrderModel Order { get; set; } = null!;
    }
}
