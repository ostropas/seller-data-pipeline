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

    public class Card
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
        public int id { get; set; }
    }

    public class Conversions
    {
        public int addToCartPercent { get; set; }
        public int cartToOrderPercent { get; set; }
        public int buyoutsPercent { get; set; }
    }

    public class Data
    {
        public int page { get; set; }
        public bool isNextPage { get; set; }
        public List<Card> cards { get; set; }
    }

    public class Object
    {
        public int id { get; set; }
        public string name { get; set; }
    }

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
    }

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
    }

    public class NmModel
    {
        public Data data { get; set; }
        public bool error { get; set; }
        public string errorText { get; set; }
        public List<AdditionalError> additionalErrors { get; set; }
    }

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
    }

    public class Statistics
    {
        public SelectedPeriod selectedPeriod { get; set; }
        public PreviousPeriod previousPeriod { get; set; }
        public PeriodComparison periodComparison { get; set; }
    }

    public class Stocks
    {
        public int stocksMp { get; set; }
        public int stocksWb { get; set; }
    }

    public class Tag
    {
        public int id { get; set; }
        public string name { get; set; }
    }
}
