using System.ComponentModel.DataAnnotations;

namespace MarketplaceAnalytics.Ozon;

internal sealed class OzonOptions
{
    public const string SectionName = "OzonSettings";

    [Required]
    public string ClientId { get; set; } = string.Empty;

    [Required]
    public string ApiKey { get; set; } = string.Empty;

    [Required]
    public string ConnectionString { get; set; } = string.Empty;
}
