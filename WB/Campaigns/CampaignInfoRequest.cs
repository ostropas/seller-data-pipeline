using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace MarketplaceAnalytics.WB.Campaigns
{
    internal class CampaignFullInfoRequest : BaseWBRequest<CampaignInfoModel>
    {
        private long campaignId;

        public CampaignFullInfoRequest (Func<HttpClient> httpClient, WbContext wbContext, LogWriter logWriter) : base(httpClient, wbContext, logWriter)
        {
        }

        protected override async Task AfterRequest(CampaignInfoModel response)
        {
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "adv/v1/fullstat";
            var query = HttpUtility.ParseQueryString(uriBuilder.Query);
            DateTime date = DateTime.UtcNow.Date;
            date = date.AddDays(-1);
            string dateStr = string.Format("{0:yyyy-MM-dd}", date);
            query["id"] = campaignId.ToString();
            query["begin"] = dateStr;
            query["end"] = dateStr;
            uriBuilder.Query = query.ToString();
            return uriBuilder.Uri.PathAndQuery;
        }

        public void SetCampaignId(long id)
        {
            campaignId = id;
        }
    }
}
