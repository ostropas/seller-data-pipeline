using System.ComponentModel.DataAnnotations;

namespace MarketplaceAnalytics.Configurable;

internal sealed class ConfigurableOptions
{
    public const string SectionName = "Configurable";

    [Required]
    public string ConnectionString { get; set; } = string.Empty;
}
