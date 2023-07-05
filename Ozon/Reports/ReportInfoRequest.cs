using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace MarketplaceAnalytics.Ozon.Reports
{
    internal class ReportInfoRequest : BaseOzonPostRequest<ReportInfoResponse>
    {
        public ReportInfoRequest(HttpClient httpClient, HttpContent? httpContent, OzonContext ozonContext) : base(httpClient, httpContent, ozonContext)
        {
        }

        protected override void AfterRequest(ReportInfoResponse response)
        {
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "v1/report/info";
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
