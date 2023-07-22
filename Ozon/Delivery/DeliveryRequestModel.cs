using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Delivery
{
    public class Filter
    {
        public string since { get; set; }
        public string to { get; set; }
    }

    public class DeliveryRequestModel
    {
        public string dir { get; set; }
        public Filter filter { get; set; }
        public int limit { get; set; }
        public int offset { get; set; }
        public bool translit { get; set; }
        public With with { get; set; }
    }

    public class With
    {
        public bool analytics_data { get; set; } = true;
        public bool financial_data { get; set; }
    }
}
