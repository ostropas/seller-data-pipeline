using MarketplaceAnalytics.WB.ReportDetail;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace MarketplaceAnalytics.WB.Sales
{
    internal class ReportRequest : BaseWBRequest<List<ReportModel>>
    {
        private long _rrdid;

        public ReportRequest (Func<HttpClient> httpClient, WbContext wbContext, LogWriter logWriter) : base(httpClient, wbContext, logWriter)
        {
        }

        public void SetRrdId(long rrdid) { _rrdid = rrdid; }

        protected override Task AfterRequest(List<ReportModel> response)
        {
            return Task.CompletedTask;
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "api/v1/supplier/reportDetailByPeriod";
            var query = HttpUtility.ParseQueryString(uriBuilder.Query);
            DateTime date = DateTime.UtcNow.Date;
            date = date.AddDays(-14);
            query["dateTo"] = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
            date = date.AddDays(-1);
            string dateStr = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
            query["dateFrom"] = dateStr ;
            query["limit"] = "100000";
            query["rrdid"] = _rrdid.ToString();
            uriBuilder.Query = query.ToString();
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
