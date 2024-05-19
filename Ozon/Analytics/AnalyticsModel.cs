using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Analytics
{
    public class AnalyticsModel : IAdditionalModelInfo
    {
        public DateTime update_time { get; set; }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]

        public long id { get; set; }
        public string ozon_id { get; set; }
        public string ozon_name { get; set; }
        public string ozon_date { get; set; }

        public float hits_view_search { get; set; }
        public float hits_view_pdp { get; set; }
        public float hits_view { get; set; }
        public float hits_tocart_search { get; set; }
        public float hits_tocart_pdp { get; set; }
        public float hits_tocart { get; set; }
        public float session_view_search { get; set; }
        public float session_view_pdp { get; set; }
        public float session_view { get; set; }
        public float conv_tocart_search { get; set; }
        public float conv_tocart_pdp { get; set; }
        public float conv_tocart { get; set; }
        public float revenue { get; set; }
        public float returns { get; set; }
        public float cancellations { get; set; }
        public float ordered_units { get; set; }
        public float delivered_units { get; set; }
        public float position_category { get; set; }

        public float adv_view_pdp { get; set; } = -1;
        public float adv_view_search_category { get; set; } = -1;
        public float adv_view_all { get; set; } = -1;
        public float adv_sum_all { get; set; } = -1;
        public float postings { get; set; } = -1;
        public float postings_premium { get; set; } = -1;
        public string store_id { get; set; }
    }


    public class AnalyticsRequestModel
    {
        public string date_from { get; set; }
        public string date_to { get; set; }
        public List<string> metrics { get; set; }
        public List<string> dimension { get; set; } = new List<string> { "sku", "day" };
        public int limit { get; set; }
        public int offset { get; set; }
    }


    internal class AnalyticsResponseModel
    {
        public AnalyticsResponseItemModel result { get; set; }
    }

    internal class AnalyticsResponseItemModel
    {
        public List<AnalyticsResponseItemDataModel> data { get; set; }
    }

    public class AnalyticsResponseItemDataModel
    {
        public List<AnalyticsResponseItemDimensionModel> dimensions { get; set; }
        public List<float> metrics { get; set; }
    }

    public class AnalyticsResponseItemDimensionModel
    {
        public string id { get; set; }
        public string name { get; set; }
    }
}
