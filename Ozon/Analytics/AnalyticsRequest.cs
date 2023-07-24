using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Analytics
{
    internal class AnalyticsRequest : BaseOzonPostRequest<AnalyticsResponseModel>
    {
        public AnalyticsRequest (Func<HttpClient> httpClient, HttpContent? httpContent, OzonContext ozonContext, LogWriter logWriter) : base(httpClient, httpContent, ozonContext, logWriter)
        {
        }

        protected override Task AfterRequest(AnalyticsResponseModel response)
        {
            return Task.CompletedTask;
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "v1/analytics/data";
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
