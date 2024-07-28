using MarketplaceAnalytics.ApiClients.Wb;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.WB.ReportDetail
{
    internal class ReportDetailCommand : ICommand
    {
        private WbApiClient _apiClient;
        private WbContext _context;
        private ILogger _logger;
        private readonly IAdditionalInfo _additionalInfo;

        public ReportDetailCommand(WbApiClient apiClient, WbContext context, ILogger<ReportDetailCommand> logger, IAdditionalInfo additionalInfo)
        {
            _apiClient = apiClient;
            _context = context;
            _logger = logger;
            _additionalInfo = additionalInfo;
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

                _additionalInfo.AddAdditionalInfo(res);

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
