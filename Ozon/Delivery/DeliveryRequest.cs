using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Delivery
{
    internal class DeliveryRequest<T, TItem> : BaseOzonPostRequest<T> where T : BaseDeliveryModel<TItem>
    {
        public DeliveryRequest (Func<HttpClient> httpClient, HttpContent? httpContent, OzonContext ozonContext, LogWriter logWriter) : base(httpClient, httpContent, ozonContext, logWriter)
        {
        }

        protected override Task AfterRequest(T response)
        {
            return Task.CompletedTask;
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "v2/posting/fbo/list";
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
