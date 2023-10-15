using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace MarketplaceAnalytics.WB.Campaigns
{
    internal class CampaignRequest : BaseWBRequest<List<CampaignResponse>>
    {
        public CampaignRequest (Func<HttpClient> httpClient, WbContext wbContext, LogWriter logWriter) : base(httpClient, wbContext, logWriter)
        {
        }

        protected override async Task AfterRequest(List<CampaignResponse> response)
        {
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "adv/v0/adverts";
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
