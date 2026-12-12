using MarketplaceAnalytics.ApiClients.Ozon;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.Ozon.Postings;

internal sealed class PostingCommand : OzonBaseCommand, ICommand
{
    private readonly RunStart _runStart;
    private readonly TimeProvider _timeProvider;
    private readonly OzonReportFileClient _reportFileClient;

    public PostingCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<PostingCommand> logger, IAdditionalInfo additionalInfo,
        RunStart runStart, TimeProvider timeProvider, OzonReportFileClient reportFileClient) : base(ozonApiClient, ozonContext, logger, additionalInfo)
    {
        _runStart = runStart;
        _timeProvider = timeProvider;
        _reportFileClient = reportFileClient;
    }

    public async Task Execute(CancellationToken cancellationToken)
    {
        DateTime now = _runStart.Utc;
        string reportCode = await _apiClient.CreatePostingReport(now.AddMonths(-3), now, cancellationToken);

        Uri reportFile = await _apiClient.WaitForReportFile(reportCode, _timeProvider, cancellationToken);
        string report = await _reportFileClient.Download(reportFile, cancellationToken);
        List<PostingModel> res = CsvConverter.Parse<PostingModel>(report);
        _additionalInfo.AddAdditionalInfo(res);
        await _ozonContext.UpsertAsync(res, row => new { row.store_id, row.posting_id, row.ozon_id }, cancellationToken);
    }

    public string GetGroup() => "OzonPosting";
}