using System.ComponentModel.DataAnnotations;

namespace MarketplaceAnalytics.WB;

internal sealed class WbOptions
{
    public const string SectionName = "WbSettings";

    [Required]
    public string AuthKey { get; set; } = string.Empty;

    [Required]
    public string ConnectionString { get; set; } = string.Empty;

    public string? SuppliersApiKey { get; set; }

    public string? AdvertApiKey { get; set; }

    public bool HasSuppliersApi => !string.IsNullOrWhiteSpace(SuppliersApiKey);

    public bool HasAdvertApi => !string.IsNullOrWhiteSpace(AdvertApiKey);
}
