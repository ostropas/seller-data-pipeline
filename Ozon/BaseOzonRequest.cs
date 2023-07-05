using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon
{
    internal abstract class BaseOzonGetRequest<T> : BaseGetRequest<T>
    {
        protected OzonContext OzonContext { get; set; }

        protected BaseOzonGetRequest(HttpClient httpClient, OzonContext ozonContext) : base(httpClient)
        {
            OzonContext  = ozonContext;
        }
    }

    internal abstract class BaseOzonPostRequest<T> : BasePostRequest<T>
    {
        protected OzonContext OzonContext { get; set; }

        protected BaseOzonPostRequest(HttpClient httpClient, HttpContent? httpContent, OzonContext ozonContext) : base(httpClient, httpContent)
        {
            OzonContext  = ozonContext;
        }
    }
}
