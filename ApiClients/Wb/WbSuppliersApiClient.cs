using MarketplaceAnalytics.WB.NmReport;

namespace MarketplaceAnalytics.ApiClients.Wb
{
    public class WbSuppliersApiClient : BaseApiClient
    {
        public WbSuppliersApiClient(HttpClient httpClient) : base(httpClient)
        {
        }

        public async Task<Data> GetNmReport(DateTime now, int daysOffset, int page, CancellationToken cancellationToken)
        {
            DateTime currentDate = now.Date;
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

            NmModel response = await PostRequest<NmModel>("api/v2/nm-report/detail", request, cancellationToken);
            if (response.error)
            {
                throw new InvalidOperationException($"Wildberries api/v2/nm-report/detail reported an error on page {page}: {ErrorText(response.errorText)}");
            }

            return response.data ?? throw new InvalidDataException($"Wildberries api/v2/nm-report/detail returned no data on page {page}");
        }
    }
}
