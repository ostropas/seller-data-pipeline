namespace MarketplaceAnalytics.WB.MpStatPrices;

/// <summary>
/// Sellers whose Wildberries prices are collected from MPStats,
/// read from the "WbSettings:MpStatSellers" array in config.json.
/// </summary>
public sealed record MpStatSettings(IReadOnlyList<string> Sellers);
