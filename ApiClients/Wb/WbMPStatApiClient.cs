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
            MpStatPricesResponse? res = await GetRequest<MpStatPricesResponse>("api/wb/get/seller", query =>
            {
                DateTime date = DateTime.UtcNow.Date;
                date = date.AddDays(-daysOffset);
                string dateStr = string.Format("{0:yyyy-MM-dd}T", date);
                query["d1"] = dateStr;
                query["d2"] = dateStr;
                query["path"] = path;
            });

            if (res == null || res.error)
            {
                return new List<MpStatPricesModel>();
            }

            return res.data;
        }
    }
}
