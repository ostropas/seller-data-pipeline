namespace MarketplaceAnalytics.Ozon.Postings;

[Serializable]
public class PostingCreateRequestModel
{
    public Filter filter { get; set; } = null!;

    public static PostingCreateRequestModel CreateRequestModel(DateTime start, DateTime end)
    {
        PostingCreateRequestModel request = new PostingCreateRequestModel
        {
            filter = new Filter()
            {
                delivery_schema = new List<string>() { "fbo" },
                processed_at_from = RequestHelpers.ConvertDateToCorretOzonFormat(start),
                processed_at_to = RequestHelpers.ConvertDateToCorretOzonFormat(end)
            }
        };
        return request;
    }
}

[Serializable]
public class Filter
{
    public string processed_at_from { get; set; } = string.Empty;
    public string processed_at_to { get; set; } = string.Empty;
    public List<string> delivery_schema { get; set; } = new();
}
