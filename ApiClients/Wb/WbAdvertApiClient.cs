using MarketplaceAnalytics.WB.Campaigns;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.ApiClients.Wb
{
    public class WbAdvertApiClient : BaseApiClient
    {
        public WbAdvertApiClient(HttpClient httpClient, ILogger<WbAdvertApiClient> logger) : base(httpClient, logger)
        {
        }

        public async Task<List<CampaignResponse>> GetCampaingins()
        {

            List<CampaignResponse>? res = await GetRequest<List<CampaignResponse>>("adv/v1/adverts");

            if (res != null)
            {
                return res;
            }
            return new();
        }

        public async Task<CampaignInfoModel?> GetCampaingInfo(CampaignResponse campaign, int daysOffset)
        {

            CampaignInfoModel? res = await GetRequest<CampaignInfoModel>("adv/v1/advert", query => {
                DateTime date = DateTime.UtcNow.Date;
                date = date.AddDays(-daysOffset);
                string dateStr = string.Format("{0:yyyy-MM-dd}", date);
                query["id"] = campaign.advertId.ToString();
                query["begin"] = dateStr;
                query["end"] = dateStr;
            });

            return res;
        }
    }
}
