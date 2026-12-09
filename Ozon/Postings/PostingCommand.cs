using MarketplaceAnalytics.ApiClients.Ozon;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.Ozon.Postings;

public class PostingCommand: OzonBaseCommand, ICommand
{
    public PostingCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<PostingCommand> logger, IAdditionalInfo additionalInfo) : base(ozonApiClient, ozonContext, logger, additionalInfo)
    {
    }

    public async Task Execute(CancellationToken cancellationToken)
    {
        string getReport = "";
        if (File.Exists("report.csv"))
        {
            getReport = await File.ReadAllTextAsync("report.csv", cancellationToken);
        }
        else
        {
            string? reportCode = await _apiClient.CreatePostingReport(DateTime.Now.AddMonths(-3), DateTime.Now);
            if (reportCode is null)
            {
                _logger.LogWarning("Ozon did not create a postings report; skipping the postings import");
                return;
            }
            getReport = await _apiClient.LoadReport(reportCode);
        }

        List<PostingModel> res = CsvConverter.CovertFromFile<PostingModel>(getReport);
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