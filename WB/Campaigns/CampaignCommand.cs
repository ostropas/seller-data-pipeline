using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.Campaigns
{
    internal class CampaignCommand : ICommand
    {
        private readonly WbContext _context;
        private readonly WbAdvertApiClient _client;
        private readonly IAdditionalInfo _additionalInfo;

        public CampaignCommand(WbContext context, WbAdvertApiClient client, IAdditionalInfo additionalInfo)
        {
            _context = context;
            _client = client;
            _additionalInfo = additionalInfo;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<CampaignResponse> campaigns = await _client.GetCampaingins();

            List<CampaignInfoModel> infos = new List<CampaignInfoModel>();

            foreach (CampaignResponse campaign in campaigns)
            {
                cancellationToken.ThrowIfCancellationRequested();
                CampaignInfoModel? info = await _client.GetCampaingInfo(campaign, 1);
                if (info == null) continue;
                info.endTime = campaign.endTime;
                info.createTime = campaign.createTime;
                info.changeTime = campaign.changeTime;
                info.startTime = campaign.startTime;
                info.name = campaign.name;
                info.dailyBudget = campaign.dailyBudget;
                info.status = campaign.status;
                info.type = campaign.type;
                infos.Add(info);
            }

            _additionalInfo.AddAdditionalInfo(infos);
            await _context.WbCampaigns.AddRangeAsync(infos, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public string GetGroup() => "WbCampaign";
    }
}
