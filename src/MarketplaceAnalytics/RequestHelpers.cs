namespace MarketplaceAnalytics;

public class RequestHelpers
{
    public static string ConvertDateToCorretOzonFormat(DateTime dateTime)
    {
        return string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", dateTime);
    }
}