using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MarketplaceAnalytics.Ozon.Stocks
{
    public class StockModel<TItem> where TItem : StockItemModel
    {
        [JsonProperty(Required = Required.Always)]
        public List<TItem> rows { get; set; } = new();
    }

    internal class StockResponse<TItem> where TItem : StockItemModel
    {
        [JsonProperty(Required = Required.Always)]
        public StockModel<TItem> result { get; set; } = null!;
    }

    public class StockItemModel : IAdditionalModelInfo, IDailySnapshot
    {
        public long sku { get; set; }
        public string warehouse_name { get;set; } = string.Empty;
        public string item_code { get; set; } = string.Empty;
        public string item_name { get; set; } = string.Empty;
        public int promised_amount { get; set; }
        public int free_to_sell_amount { get; set; }
        public int reserved_amount { get; set; }
        public DateTime update_time { get; set; }
        public DateOnly snapshot_date { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
        public string store_id { get; set; } = string.Empty;
    }

    public class ConfigurableStockItemModel : StockItemModel, IAdditionalModelGroupInfo
    {
        public string store_group { get; set; } = string.Empty;
    }
}
