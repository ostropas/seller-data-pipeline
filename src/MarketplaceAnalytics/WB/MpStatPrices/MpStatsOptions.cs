using Microsoft.Extensions.Configuration;
using System.ComponentModel.DataAnnotations;

namespace MarketplaceAnalytics.WB.MpStatPrices;

// Keys stay inside "WbSettings" so existing configuration files keep working.
internal sealed class MpStatsOptions
{
    public const string SectionName = WbOptions.SectionName;

    [Required]
    [ConfigurationKeyName("MpStatApiKey")]
    public string ApiKey { get; set; } = string.Empty;

    [ConfigurationKeyName("MpStatSellers")]
    public List<string> Sellers { get; set; } = [];
}
