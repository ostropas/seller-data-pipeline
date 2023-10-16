using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB.Campaigns
{
    internal class CampaignCommand : ICommand
    {
        private Func<HttpClient> HttpClient { get; set; }
        private WbContext Context { get; set; }
        private LogWriter LogWriter { get; set; }
        internal CampaignCommand (Func<HttpClient> httpClientCreator, WbContext context, LogWriter logWriter) { 
            HttpClient = httpClientCreator;
            Context = context;
            LogWriter = logWriter;
        }

        public void Dispose()
        {
        }

        public async Task Execute()
        {
            CampaignRequest request = new CampaignRequest(HttpClient, Context, LogWriter);
            await RequestHelper.TryRunRequest(request);
            List<CampaignResponse> campaigns = request.Result;
            request.Dispose();

            List<CampaignInfoModel> infos = new List<CampaignInfoModel>();

            CampaignFullInfoRequest campaignFullInfoRequest = new CampaignFullInfoRequest(HttpClient, Context, LogWriter);
            foreach (CampaignResponse campaign in campaigns)
            {
                campaignFullInfoRequest.SetCampaignId(campaign.advertId);
                await RequestHelper.TryRunRequest(campaignFullInfoRequest, 10, 10);

                if (campaignFullInfoRequest.Result == null)
                {
                    continue;
                }

                CampaignInfoModel info = campaignFullInfoRequest.Result;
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
            campaignFullInfoRequest.Dispose();

            foreach (CampaignInfoModel item in infos)
            {
                item.update_time = DateTime.UtcNow;
            }

            Context.ExecuteOperation(() =>
            {
                Context.WbCampaigns.AddRangeAsync(infos);
                Context.SaveChanges();
            });
        }
    }
}
