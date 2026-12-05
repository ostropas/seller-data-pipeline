namespace MarketplaceAnalytics.Ozon.Postings;

public class Result
{
    public string code { get; set; } = string.Empty;
}

public class PostingCreateResponseModel
{
    public int code { get; set; } = -1;
    public Result result { get; set; } = null!;
}