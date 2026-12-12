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
        private readonly RunStart _runStart;
        private readonly TimeProvider _timeProvider;

        public ReportDetailCommand(WbApiClient apiClient, WbContext context, ILogger<ReportDetailCommand> logger, IAdditionalInfo additionalInfo,
            RunStart runStart, TimeProvider timeProvider)
        {
            _apiClient = apiClient;
            _context = context;
            _logger = logger;
            _additionalInfo = additionalInfo;
            _runStart = runStart;
            _timeProvider = timeProvider;
        }

        internal const int MaxPages = 100;

        public async Task Execute(CancellationToken cancellationToken)
        {
            if (_runStart.Utc.DayOfWeek != DayOfWeek.Tuesday) return;

            List<ReportModel> reportModels = new List<ReportModel>();
            long rrid = 0;
            for (int page = 1; ; page++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                List<ReportModel> res = await _apiClient.GetReports(rrid, _runStart.Utc, 8, cancellationToken);
                if (res.Count == 0)
                {
                    break;
                }

                if (page > MaxPages)
                {
                    throw new InvalidOperationException($"Wildberries api/v5/supplier/reportDetailByPeriod has more than {MaxPages} pages");
                }

                _additionalInfo.AddAdditionalInfo(res);

                rrid = res.Last().rrd_id;

                reportModels.AddRange(res);

                await Task.Delay(TimeSpan.FromSeconds(10), _timeProvider, cancellationToken);
            }

            await _context.UpsertAsync(reportModels, row => new { row.store_id, row.rrd_id }, cancellationToken);
        }

        public string GetGroup() => "WbReport";
    }
}
