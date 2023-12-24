using MarketplaceAnalytics.ApiClients.Wb;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.WB.ReportDetail
{
    internal class ReportDetailCommand : ICommand
    {
        private WbApiClient _apiClient;
        private WbContext _context;
        private ILogger _logger;

        public ReportDetailCommand(WbApiClient apiClient, WbContext context, ILogger<ReportDetailCommand> logger)
        {
            _apiClient = apiClient;
            _context = context;
            _logger = logger;
        }

        public async Task Execute()
        {
            DateTime date = DateTime.UtcNow.Date;
            if (date.DayOfWeek != DayOfWeek.Tuesday) return;

            List<ReportModel> reportModels = new List<ReportModel>();
            int maxCount = 100;
            long rrid = 0;
            while (true && maxCount-- > 0)
            {
                List<ReportModel> res = await _apiClient.GetReports(rrid, 8);
                if (res.Count == 0)
                {
                    break;
                }

                foreach (var item in res) { 
                    item.update_time = DateTime.UtcNow;
                }

                rrid = res.Last().rrd_id;

                reportModels.AddRange(res);

                await Task.Delay(TimeSpan.FromSeconds(10));
            }

            await _context.WbReports.AddRangeAsync(reportModels);
            await _context.SaveChangesAsync();
        }

        public string GetGroup() => "WbReport";
    }
}
