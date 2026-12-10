using MarketplaceAnalytics.WB.NmReport;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.ApiClients.Wb
{
    public class WbSuppliersApiClient : BaseApiClient
    {
        public WbSuppliersApiClient(HttpClient httpClient, ILogger<WbSuppliersApiClient> logger) : base(httpClient, logger)
        {
        }

        public async Task<Data> GetNmReport(int daysOffset, int page)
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

            NmModel response = await PostRequest<NmModel>("api/v2/nm-report/detail", request);
            if (response.error)
            {
                throw new InvalidOperationException($"Wildberries api/v2/nm-report/detail reported an error on page {page}: {ErrorText(response.errorText)}");
            }

            return response.data ?? throw new InvalidDataException($"Wildberries api/v2/nm-report/detail returned no data on page {page}");
        }
    }
}
