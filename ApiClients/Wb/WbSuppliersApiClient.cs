using MarketplaceAnalytics.WB.NmReport;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.ApiClients.Wb
{
    public class WbSuppliersApiClient : BaseApiClient
    {
        public WbSuppliersApiClient(HttpClient httpClient, ILogger<WbSuppliersApiClient> logger) : base(httpClient, logger)
        {
        }

        public async Task<Data?> GetNmReport(int daysOffset, int page)
        {
            DateTime currentDate = DateTime.UtcNow.Date;
            string end = string.Format("{0:yyyy-MM-dd} {0:HH:mm:ss}", currentDate);
            string begin = string.Format("{0:yyyy-MM-dd} {0:HH:mm:ss}", currentDate.AddDays(-daysOffset));

            var request = new
            {
                period = new
                {
                    begin,
                    end
                },
                page
            };

            NmModel response = await PostRequest<NmModel>("content/v1/analytics/nm-report/detail", request);

            if (response != null)
            {
                if (response.error)
                {
                    _logger.LogError(response.errorText);
                    return null;
                }
                return response.data;
            }

            return null;
        }
    }
}
