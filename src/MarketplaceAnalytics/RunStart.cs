namespace MarketplaceAnalytics;

// Read once: every request of a run asks for the same period, even when the run crosses midnight UTC.
internal sealed class RunStart(TimeProvider timeProvider)
{
    public DateTime Utc { get; } = timeProvider.GetUtcNow().UtcDateTime;
}
