using MarketplaceAnalytics.WB.MpStatPrices;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.ApiClients.Wb
{
    public class WbMPStatApiClient : BaseApiClient
    {
        public WbMPStatApiClient(HttpClient httpClient, ILogger<WbMPStatApiClient> logger) : base(httpClient, logger)
        {
        }

        public async Task<List<MpStatPricesModel>> GetPrices(string path, int daysOffset)
        {
            MpStatPricesResponse res = await GetRequest<MpStatPricesResponse>("api/wb/get/seller", query =>
            {
                DateTime date = DateTime.UtcNow.Date;
                date = date.AddDays(-daysOffset);
                string dateStr = string.Format("{0:yyyy-MM-dd}T", date);
                query["d1"] = dateStr;
                query["d2"] = dateStr;
                query["path"] = path;
            });

            if (res.error)
            {
                throw new InvalidOperationException($"MPStats api/wb/get/seller reported an error for seller {path}");
            }

            return res.data ?? throw new InvalidDataException($"MPStats api/wb/get/seller returned no data for seller {path}");
        }
    }
}
