using Newtonsoft.Json;
using MarketplaceAnalytics.Ozon.Delivery;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Delivery
{

    public class BaseProduct<TDelivery>
    {
        public int sku { get; set; }
        public string name { get; set; } = string.Empty;
        public int quantity { get; set; }
        public string offer_id { get; set; } = string.Empty;
        public string price { get; set; } = string.Empty;
        public string currency_code { get; set; } = string.Empty;
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
        [ForeignKey("Delivery")]
        public long delivery_id { get; set; }
        public virtual TDelivery Delivery { get; set; } = default!;
    }

    [Table("ozon_products")]
    public class Product : BaseProduct<DeliveryItemModel> { }
    [Table("ozon_daily_products")]
    public class DailyProduct : BaseProduct<DailyDeliveryItemModel> { }


    public class BaseDeliveryModel<T>
    {
        [JsonProperty(Required = Required.Always)]
        public List<T> result { get; set; } = new();
    }

    public class DeliveryModel : BaseDeliveryModel<DeliveryItemModel> {}
    public class DailyDeliveryModel : BaseDeliveryModel<DailyDeliveryItemModel> {}


    public class BaseAnalyticsData<TDelivery>
    {
        public string region { get; set; } = string.Empty;
        public string city { get; set; } = string.Empty;
        public string delivery_type { get; set; } = string.Empty;
        public bool is_premium { get; set; }
        public string payment_type_group_name { get; set; } = string.Empty;
        public long warehouse_id { get; set; }
        public string warehouse_name { get; set; } = string.Empty;
        public bool is_legal { get; set; }

        [ForeignKey("Delivery")]
        public long delivery_id { get; set; }
        public virtual TDelivery Delivery { get; set; } = default!;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
    }

    public class BaseFinancialData<TDelivery, TFinacialProduct>
    {
        public List<TFinacialProduct> products { get; set; } = new();

        public string? cluster_from { get; set; }
        public string? cluster_to { get; set; }

        [ForeignKey("Delivery")]
        public long delivery_id { get; set; }
        public virtual TDelivery Delivery { get; set; } = default!;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
    }

    public class BaseFinancialProduct<TFinancialData>
    {
        public decimal commission_amount { get; set; }
        public long commission_percent { get; set; }
        public decimal payout { get; set; }
        public long  product_id { get; set; }
        public string currency_code { get; set; } = string.Empty;
        public decimal old_price { get; set; }
        public decimal price { get; set; }
        public decimal total_discount_value { get; set; }
        public double total_discount_percent { get; set; }
        public long quantity { get; set; }
        public string client_price { get; set; } = string.Empty;


        [ForeignKey("FinancialData")]
        public long financialData_id { get; set; }
        public virtual TFinancialData FinancialData { get; set; } = default!;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
    }

    [Table("ozon_financial_product")]
    public class FinancialProduct :  BaseFinancialProduct<FinancialData>{}
    [Table("ozon_daily_financial_product")]
    public class DailyFinancialProduct :  BaseFinancialProduct<DailyFinancialData>{}


    [Table("ozon_delivery_analytics_data")]
    public class AnalyticsData : BaseAnalyticsData<DeliveryItemModel> { }
    [Table("ozon_daily_delivery_analytics_data")]
    public class DailyAnalyticsData : BaseAnalyticsData<DailyDeliveryItemModel> { }

    [Table("ozon_delivery_financial_data")]
    public class FinancialData : BaseFinancialData<DeliveryItemModel, FinancialProduct> { }
    [Table("ozon_daily_delivery_financial_data")]
    public class DailyFinancialData : BaseFinancialData<DailyDeliveryItemModel, DailyFinancialProduct> { }


    public class BaseDeliveryItemModel<TProduct, TAnalytics, TFinancial> : IAdditionalModelInfo
    {
        public ulong order_id { get; set; }
        public string order_number { get; set; } = string.Empty;
        public string posting_number { get; set; } = string.Empty;
        public string status { get; set; } = string.Empty;
        public int cancel_reason_id { get; set; }
        public DateTime created_at { get; set; }
        public DateTime in_process_at { get; set; }
        public List<TProduct> products { get; set; } = new();
        public TAnalytics analytics_data { get; set; } = default!;
        public TFinancial financial_data { get; set; } = default!;

        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
        public string store_id { get; set; } = string.Empty;
    }

    public class DeliveryItemModel : BaseDeliveryItemModel<Product, AnalyticsData, FinancialData>{}

    public class DailyDeliveryItemModel : BaseDeliveryItemModel<DailyProduct, DailyAnalyticsData, DailyFinancialData>, IDailySnapshot
    {
        public DateOnly snapshot_date { get; set; }
    }
}
