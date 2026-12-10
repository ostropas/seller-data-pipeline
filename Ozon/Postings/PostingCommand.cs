using MarketplaceAnalytics.ApiClients.Ozon;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.Ozon.Postings;

internal sealed class PostingCommand : OzonBaseCommand, ICommand
{
    private readonly TimeProvider _timeProvider;
    private readonly OzonReportFileClient _reportFileClient;

    public PostingCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<PostingCommand> logger, IAdditionalInfo additionalInfo,
        TimeProvider timeProvider, OzonReportFileClient reportFileClient) : base(ozonApiClient, ozonContext, logger, additionalInfo)
    {
        _timeProvider = timeProvider;
        _reportFileClient = reportFileClient;
    }

    public async Task Execute(CancellationToken cancellationToken)
    {
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        string? reportCode = await _apiClient.CreatePostingReport(now.AddMonths(-3), now);
        if (reportCode is null)
        {
            _logger.LogWarning("Ozon did not create a postings report; skipping the postings import");
            return;
        }

        Uri reportFile = await _apiClient.WaitForReportFile(reportCode, _timeProvider);
        string report = await _reportFileClient.Download(reportFile, cancellationToken);
        List<PostingModel> res = CsvConverter.Parse<PostingModel>(report);
        List<PostingModel> itemsToDelete = new();

        foreach (PostingModel postingModel in res)
        {
            PostingModel? foundElement = _ozonContext.OzonPostings.FirstOrDefault(x =>
                x.posting_id == postingModel.posting_id && x.ozon_id == postingModel.ozon_id);
            if (foundElement != null)
            {
                itemsToDelete.Add(foundElement);
            }
        }

        foreach (PostingModel postingModel in itemsToDelete)
        {
            _ozonContext.OzonPostings.Remove(postingModel);
        } 
        
        _additionalInfo.AddAdditionalInfo(res);
        await _ozonContext.OzonPostings.AddRangeAsync(res, cancellationToken);
        await _ozonContext.SaveChangesAsync(cancellationToken);
        
    }
    
    public string GetGroup() => "OzonPosting";
}