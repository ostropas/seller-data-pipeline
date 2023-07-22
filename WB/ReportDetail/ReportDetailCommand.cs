using MarketplaceAnalytics.WB.Sales;

namespace MarketplaceAnalytics.WB.ReportDetail
{
    internal class ReportDetailCommand : ICommand
    {
        private HttpClient HttpClient { get; set; }
        private WbContext Context { get; set; }
        private LogWriter LogWriter { get; set; }
        public ReportDetailCommand (HttpClient httpClient, WbContext context, LogWriter logWriter) { 
            HttpClient = httpClient;
            Context = context;
            LogWriter = logWriter;
        }

        public async Task Execute()
        {
            ReportRequest request = new ReportRequest(HttpClient, Context, LogWriter);

            List<ReportModel> reportModels = new List<ReportModel>();
            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                await RequestHelper.TryRunRequest(request);
                if (request.Result == null || request.Result.Count == 0)
                {
                    break;
                }

                foreach (var item in request.Result) { 
                    item.update_time = DateTime.UtcNow;
                }

                request.SetRrdId(request.Result.Last().rrd_id);

                reportModels.AddRange(request.Result);

                await Task.Delay(TimeSpan.FromSeconds(10));
            }

            await Context.WbReports.AddRangeAsync(reportModels);
            await Context.SaveChangesAsync();

        }
    }
}
