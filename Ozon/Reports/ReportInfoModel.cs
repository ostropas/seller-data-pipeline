using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Reports
{
    public class ReportInfoModel
    {
        public string code { get; set; }
        public string status { get; set; }
        public string error { get; set; }
        public string file { get; set; }
        public string report_type { get; set; }
        public DateTime created_at { get; set; }
    }

    public class ReportInfoResponse
    {
        public ReportInfoModel result { get; set; }
    }
}
