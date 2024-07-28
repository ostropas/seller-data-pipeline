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
        public string field { get; set; }
        public string description { get; set; }
    }

    [Table("wb_nm_cards")]
    public class CardModel : IAdditionalModelInfo
    {
        public int nmID { get; set; }
        public string vendorCode { get; set; }
        public string brandName { get; set; }
        public List<Tag> tags { get; set; }
        public Object @object { get; set; }
        public Statistics statistics { get; set; }
        public Stocks stocks { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }
        public string store_id { get; set; }
        public DateTime update_time { get; set; }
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
        public List<CardModel> cards { get; set; }
    }

    [Table("wb_nm_objects")]
    public class Object
    {
        public int id { get; set; }
        public string name { get; set; }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long internal_id { get; set; }

        [ForeignKey("Card")]
        public long card_id { get; set; }
        public virtual CardModel Card { get; set; }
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
        public Conversions conversions { get; set; }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [ForeignKey("Statistics")]
        public long statistics_id { get; set; }
        public virtual Statistics Statistics { get; set; }
    }

    [Table("wb_nm_previous_period")]
    public class PreviousPeriod
    {
        public string begin { get; set; }
        public string end { get; set; }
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
        public Conversions conversions { get; set; }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [ForeignKey("Statistics")]
        public long statistics_id { get; set; }
        public virtual Statistics Statistics { get; set; }
    }

    public class NmModel
    {
        public Data data { get; set; }
        public bool error { get; set; }
        public string errorText { get; set; }
        public List<AdditionalError> additionalErrors { get; set; }
    }

    [Table("wb_nm_selected_period")]
    public class SelectedPeriod
    {
        public string begin { get; set; }
        public string  end { get; set; }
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
        public Conversions conversions { get; set; }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [ForeignKey("Statistics")]
        public long statistics_id { get; set; }
        public virtual Statistics Statistics { get; set; }
    }

    [Table("wb_nm_statistics")]
    public class Statistics
    {
        public SelectedPeriod selectedPeriod { get; set; }
        public PreviousPeriod previousPeriod { get; set; }
        public PeriodComparison periodComparison { get; set; }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long id { get; set; }

        [ForeignKey("Card")]
        public long card_id { get; set; }
        public virtual CardModel Card { get; set; }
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
        public virtual CardModel Card { get; set; }
    }

    [Table("wb_nm_tags")]
    public class Tag
    {
        public int id { get; set; }
        public string name { get; set; }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long internal_id { get; set; }

        [ForeignKey("Card")]
        public long card_id { get; set; }
        public virtual CardModel Card { get; set; }
    }
}
