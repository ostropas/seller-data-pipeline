namespace MarketplaceAnalytics.Ozon.Reports;

public class Result
{
    public string code { get; set; }
    public string status { get; set; }
    public string error { get; set; }
    public string file { get; set; }
    public string report_type { get; set; }
    public DateTime created_at { get; set; }
}

public class ReportResponseModel
{
    public Result result { get; set; }
}