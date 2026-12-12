using Newtonsoft.Json;
namespace MarketplaceAnalytics.Ozon.Reports;

public class Result
{
    public string code { get; set; } = string.Empty;
    public string status { get; set; } = string.Empty;
    public string error { get; set; } = string.Empty;
    public string file { get; set; } = string.Empty;
    public string report_type { get; set; } = string.Empty;
    public DateTime created_at { get; set; }
}

public class ReportResponseModel
{
    [JsonProperty(Required = Required.Always)]
    public Result result { get; set; } = null!;
}