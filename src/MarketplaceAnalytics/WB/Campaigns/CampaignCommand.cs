using MarketplaceAnalytics.ApiClients.Wb;

namespace MarketplaceAnalytics.WB.Campaigns
{
    internal class CampaignCommand : ICommand
    {
        private readonly WbContext _context;
        private readonly WbAdvertApiClient _client;
        private readonly IAdditionalInfo _additionalInfo;
        private readonly RunStart _runStart;

        public CampaignCommand(WbContext context, WbAdvertApiClient client, IAdditionalInfo additionalInfo, RunStart runStart)
        {
            _context = context;
            _client = client;
            _additionalInfo = additionalInfo;
            _runStart = runStart;
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            (List<CampaignInfoModel> infos, AggregateException? failure) = await ReadCampaigns(_client, _runStart.Utc, cancellationToken);

            if (infos.Count > 0)
            {
                _additionalInfo.AddAdditionalInfo(infos);
                infos = _context.LastPerKey(infos, info => info.advertId);
                string store = infos[0].store_id;
                DateOnly day = infos[0].snapshot_date;
                List<int> advertIds = infos.Select(info => info.advertId).ToList();
                await _context.ReplaceAsync(
                    _context.WbCampaigns.Where(info => info.store_id == store && info.snapshot_date == day && advertIds.Contains(info.advertId)),
                    infos, cancellationToken);
            }

            if (failure is not null)
            {
                throw failure;
            }
        }

        // One unreadable campaign must not cost the others: the command saves what was read, then fails with the rest.
        internal static async Task<(List<CampaignInfoModel> Infos, AggregateException? Failure)> ReadCampaigns(
            WbAdvertApiClient client, DateTime now, CancellationToken cancellationToken)
        {
            List<CampaignResponse> campaigns = await client.GetCampaingins(cancellationToken);
            List<CampaignInfoModel> infos = new List<CampaignInfoModel>();
            List<(long AdvertId, Exception Error)> failures = new();

            foreach (CampaignResponse campaign in campaigns)
            {
                cancellationToken.ThrowIfCancellationRequested();
                CampaignInfoModel? info;
                try
                {
                    info = await client.GetCampaingInfo(campaign, now, 1, cancellationToken);
                }
                catch (Exception e) when (!cancellationToken.IsCancellationRequested)
                {
                    failures.Add((campaign.advertId, e));
                    continue;
                }

                if (info is null)
                {
                    continue;
                }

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

            AggregateException? failure = failures.Count == 0
                ? null
                : new AggregateException(
                    $"Wildberries adv/v1/advert failed for {failures.Count} of {campaigns.Count} campaigns: {string.Join(", ", failures.Select(f => f.AdvertId))}",
                    failures.Select(f => f.Error));
            return (infos, failure);
        }

        public string GetGroup() => "WbCampaign";
    }
}
