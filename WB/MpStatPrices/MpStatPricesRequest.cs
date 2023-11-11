using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace MarketplaceAnalytics.WB.MpStatPrices
{
    internal class MpStatPricesRequest : BaseWBRequest<MpStatPricesResponse>
    {
        private string _path;
        public MpStatPricesRequest  (Func<HttpClient> httpClient, WbContext wbContext, LogWriter logWriter, string path) : base(httpClient, wbContext, logWriter)
        {
            _path = path;
        }

        protected override async Task AfterRequest(MpStatPricesResponse response)
        {
            if (response.error)
            {
                LogWriter.Log("Error in mpstat request");
                return; 
            }
            foreach (var item in response.data)
            {
                item.update_time = DateTime.UtcNow;
            }

            WbContext.ExecuteOperation(() =>
            {
                WbContext.WbMpStatPrices.AddRange(response.data);
                WbContext.SaveChanges();
            });
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "api/wb/get/seller";
            var query = HttpUtility.ParseQueryString(uriBuilder.Query);
            DateTime date = DateTime.UtcNow.Date;
            date = date.AddDays(-1);
            string dateStr = string.Format("{0:yyyy-MM-dd}T", date);
            query["d1"] = dateStr;
            query["d2"] = dateStr;
            query["path"] = _path;
            uriBuilder.Query = query.ToString();
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
