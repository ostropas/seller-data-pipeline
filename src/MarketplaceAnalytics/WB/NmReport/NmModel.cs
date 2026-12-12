using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB.NmReport
{
    public class AdditionalError
    {
        public string field { get; set; } = string.Empty;
        public string description { get; set; } = string.Empty;
    }

    [Table("wb_nm_cards")]
    public class CardModel : IAdditionalModelInfo, IDailySnapshot
    {
        public int nmID { get; set; }
        public string vendorCode { get; set; } = string.Empty;
        public string brandName { get; set; } = string.Empty;
        public List<Tag> tags { get; set; } = new();
        public Object @object { get; set; } = null!;
        public Statistics statistics { get; set; } = null!;
        public Stocks stocks { get; set; } = null!;
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
        public string store_id { get; set; } = string.Empty;
        public DateTime update_time { get; set; }
        public DateOnly snapshot_date { get; set; }
    }

    [Table("wb_nm_conversions")]
    public class Conversions
    {
        public int addToCartPercent { get; set; }
        public int cartToOrderPercent { get; set; }
        public int buyoutsPercent { get; set; }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [Key, ForeignKey("selectedPeriod")]
        public virtual SelectedPeriod? SelectedPeriod { get; set; }

        [Key, ForeignKey("previousPeriod")]
        public virtual PreviousPeriod? PreviousPeriod { get; set; }

        [Key, ForeignKey("periodComparison")]
        public virtual PeriodComparison? PeriodComparison { get; set; }
    }

    public class Data
    {
        public int page { get; set; }
        public bool isNextPage { get; set; }
        [JsonProperty(Required = Required.Always)]
        public List<CardModel> cards { get; set; } = new();
    }

    [Table("wb_nm_objects")]
    public class Object
    {
        public int id { get; set; }
        public string name { get; set; } = string.Empty;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long internal_id { get; set; }

        [ForeignKey("Card")]
        public long card_id { get; set; }
        public virtual CardModel Card { get; set; } = null!;
    }

    [Table("wb_nm_period_comparison")]
    public class PeriodComparison
    {
        public int openCardDynamics { get; set; }
        public int addToCartDynamics { get; set; }
        public int ordersCountDynamics { get; set; }
        public int ordersSumRubDynamics { get; set; }
        public int buyoutsCountDynamics { get; set; }
        public int buyoutsSumRubDynamics { get; set; }
        public int cancelCountDynamics { get; set; }
        public int cancelSumRubDynamics { get; set; }
        public int avgOrdersCountPerDayDynamics { get; set; }
        public int avgPriceRubDynamics { get; set; }
        public Conversions conversions { get; set; } = null!;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [ForeignKey("Statistics")]
        public long statistics_id { get; set; }
        public virtual Statistics Statistics { get; set; } = null!;
    }

    [Table("wb_nm_previous_period")]
    public class PreviousPeriod
    {
        public string begin { get; set; } = string.Empty;
        public string end { get; set; } = string.Empty;
        public int openCardCount { get; set; }
        public int addToCartCount { get; set; }
        public int ordersCount { get; set; }
        public int ordersSumRub { get; set; }
        public int buyoutsCount { get; set; }
        public int buyoutsSumRub { get; set; }
        public int cancelCount { get; set; }
        public int cancelSumRub { get; set; }
        public int avgPriceRub { get; set; }
        public double avgOrdersCountPerDay { get; set; }
        public Conversions conversions { get; set; } = null!;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [ForeignKey("Statistics")]
        public long statistics_id { get; set; }
        public virtual Statistics Statistics { get; set; } = null!;
    }

    public class NmModel
    {
        // An error answer comes with "data": null; the error flag is checked first.
        [JsonProperty(Required = Required.AllowNull)]
        public Data? data { get; set; }
        public bool error { get; set; }
        public string errorText { get; set; } = string.Empty;
        public List<AdditionalError> additionalErrors { get; set; } = new();
    }

    [Table("wb_nm_selected_period")]
    public class SelectedPeriod
    {
        public string begin { get; set; } = string.Empty;
        public string  end { get; set; } = string.Empty;
        public int openCardCount { get; set; }
        public int addToCartCount { get; set; }
        public int ordersCount { get; set; }
        public int ordersSumRub { get; set; }
        public int buyoutsCount { get; set; }
        public int buyoutsSumRub { get; set; }
        public int cancelCount { get; set; }
        public int cancelSumRub { get; set; }
        public int avgPriceRub { get; set; }
        public int avgOrdersCountPerDay { get; set; }
        public Conversions conversions { get; set; } = null!;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [ForeignKey("Statistics")]
        public long statistics_id { get; set; }
        public virtual Statistics Statistics { get; set; } = null!;
    }

    [Table("wb_nm_statistics")]
    public class Statistics
    {
        public SelectedPeriod selectedPeriod { get; set; } = null!;
        public PreviousPeriod previousPeriod { get; set; } = null!;
        public PeriodComparison periodComparison { get; set; } = null!;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [ForeignKey("Card")]
        public long card_id { get; set; }
        public virtual CardModel Card { get; set; } = null!;
    }

    [Table("wb_nm_stocks")]
    public class Stocks
    {
        public int stocksMp { get; set; }
        public int stocksWb { get; set; }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [ForeignKey("Card")]
        public long card_id { get; set; }
        public virtual CardModel Card { get; set; } = null!;
    }

    [Table("wb_nm_tags")]
    public class Tag
    {
        public int id { get; set; }
        public string name { get; set; } = string.Empty;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long internal_id { get; set; }

        [ForeignKey("Card")]
        public long card_id { get; set; }
        public virtual CardModel Card { get; set; } = null!;
    }
}
