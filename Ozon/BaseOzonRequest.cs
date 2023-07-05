using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon
{
    internal abstract class BaseOzonRequest<T> : BaseGetRequest<T>
    {
        protected OzonContext OzonContext { get; set; }

        protected BaseOzonRequest(HttpClient httpClient, OzonContext wbContext) : base(httpClient)
        {
            OzonContext  = wbContext;
        }
    }

    internal abstract class BaseOzonPostRequest<T> : BasePostRequest<T>
    {
        protected OzonContext OzonContext { get; set; }

        protected BaseOzonPostRequest(HttpClient httpClient, HttpContent? httpContent, OzonContext wbContext) : base(httpClient, httpContent)
        {
            OzonContext  = wbContext;
        }
    }
}
