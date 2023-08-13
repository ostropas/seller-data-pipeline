using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Orders
{
    internal class OrderSupplyRequest : BaseOzonPostRequest<OrderSupplyResponseModel>
    {
        public OrderSupplyRequest(Func<HttpClient> httpClient, HttpContent? httpContent, OzonContext ozonContext, LogWriter logWriter) : base(httpClient, httpContent, ozonContext, logWriter)
        {
        }

        protected override Task AfterRequest(OrderSupplyResponseModel response)
        {
            return Task.CompletedTask;
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "v1/supply-order/list";
            return uriBuilder.Uri.PathAndQuery;
        }
    }

    internal class OrderSupplyItemRequest : BaseOzonPostRequest<OrderSupplyItemResponseModel>
    {
        public OrderSupplyItemRequest(Func<HttpClient> httpClient, HttpContent? httpContent, OzonContext ozonContext, LogWriter logWriter) : base(httpClient, httpContent, ozonContext, logWriter)
        {
        }

        protected override Task AfterRequest(OrderSupplyItemResponseModel response)
        {
            return Task.CompletedTask;
        }

        protected override string Url()
        {
            var uriBuilder = new UriBuilder();
            uriBuilder.Path = "v1/supply-order/items";
            return uriBuilder.Uri.PathAndQuery;
        }
    }
}
