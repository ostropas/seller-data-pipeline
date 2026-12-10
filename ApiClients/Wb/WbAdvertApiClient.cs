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

            // A seller without campaigns gets 204 instead of an empty list.
            return await GetRequestOrNoContent<List<CampaignResponse>>("adv/v1/adverts") ?? [];
        }

        // Null when Wildberries has no statistics for the campaign that day and answers with 204.
        public async Task<CampaignInfoModel?> GetCampaingInfo(CampaignResponse campaign, int daysOffset)
        {

            CampaignInfoModel? res = await GetRequestOrNoContent<CampaignInfoModel>("adv/v1/advert", query => {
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
