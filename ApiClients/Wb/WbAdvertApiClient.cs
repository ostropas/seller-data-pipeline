using MarketplaceAnalytics.WB.Campaigns;

namespace MarketplaceAnalytics.ApiClients.Wb
{
    public class WbAdvertApiClient : BaseApiClient
    {
        public WbAdvertApiClient(HttpClient httpClient) : base(httpClient)
        {
        }

        public async Task<List<CampaignResponse>> GetCampaingins(CancellationToken cancellationToken)
        {

            // A seller without campaigns gets 204 instead of an empty list.
            return await GetRequestOrNoContent<List<CampaignResponse>>("adv/v1/adverts", null, cancellationToken) ?? [];
        }

        // Null when Wildberries has no statistics for the campaign that day and answers with 204.
        public async Task<CampaignInfoModel?> GetCampaingInfo(CampaignResponse campaign, DateTime now, int daysOffset, CancellationToken cancellationToken)
        {

            CampaignInfoModel? res = await GetRequestOrNoContent<CampaignInfoModel>("adv/v1/advert", query => {
                DateTime date = now.Date;
                date = date.AddDays(-daysOffset);
                string dateStr = string.Format("{0:yyyy-MM-dd}", date);
                query["id"] = campaign.advertId.ToString();
                query["begin"] = dateStr;
                query["end"] = dateStr;
            }, cancellationToken);

            return res;
        }
    }
}
