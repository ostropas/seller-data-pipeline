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

        protected BaseOzonGetRequest(Func<HttpClient> httpClient, OzonContext ozonContext, LogWriter logWriter) : base(httpClient, logWriter)
        {
            OzonContext  = ozonContext;
        }
    }

    internal abstract class BaseOzonPostRequest<T> : BasePostRequest<T>
    {
        protected OzonContext OzonContext { get; set; }

        protected BaseOzonPostRequest(Func<HttpClient> httpClient, HttpContent? httpContent, OzonContext ozonContext, LogWriter logWriter) : base(httpClient, httpContent, logWriter)
        {
            OzonContext  = ozonContext;
        }
    }
}
