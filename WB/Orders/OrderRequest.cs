using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace MarketplaceAnalytics.WB.Orders
{
    internal class OrderRequest : BaseWBRequest<List<OrderModel>>
    {
        public OrderRequest (Func<HttpClient> httpClient, WbContext wbContext, LogWriter logWriter) : base(httpClient, wbContext, logWriter)
        {
        }

        protected override async Task AfterRequest(List<OrderModel> response)
        {
            foreach (var item in response)
            {
                item.update_time = DateTime.UtcNow;
            }

            WbContext.ExecuteOperation(() =>
            {
                WbContext.WbOrders.AddRange(response);
                WbContext.SaveChanges();
            });
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "api/v1/supplier/orders";
            var query = HttpUtility.ParseQueryString(uriBuilder.Query);
            DateTime date = DateTime.UtcNow.Date;
            query["dateTo"] = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
            date = date.AddDays(-1);
            string dateStr = string.Format("{0:yyyy-MM-dd}T{0:HH:mm:ss}Z", date);
            query["dateFrom"] = dateStr ;
            uriBuilder.Query = query.ToString();
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
