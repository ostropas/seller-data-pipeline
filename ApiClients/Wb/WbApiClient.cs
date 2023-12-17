using MarketplaceAnalytics.WB.ReportDetail;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics.ApiClients.Wb
{
    public class WbApiClient : BaseApiClient
    {
        public WbApiClient(HttpClient httpClient, ILogger<WbApiClient> logger) : base(httpClient, logger)
        {
        }

        public async Task<List<ReportModel>> GetReports(long rrid, int daysRange)
        {
            List<ReportModel> res = await GetRequest<List<ReportModel>>("api/v1/supplier/reportDetailByPeriod", opt =>
            {

                DateTime date = DateTime.UtcNow.Date;
                opt["dateTo"] = string.Format("{0:yyyy-MM-dd}", date);
                date = date.AddDays(-daysRange);
                string dateStr = string.Format("{0:yyyy-MM-dd}", date);
                opt["dateFrom"] = dateStr ;
                opt["limit"] = "100000";
                opt["rrdid"] = rrid.ToString();
            });

            if (res != null)
            {
                return res;
            }
            return new();
        }
    }
}
