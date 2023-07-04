using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB
{
    internal abstract class BaseWBRequest<T> : BaseGetRequest<T>
    {
        protected WbContext WbContext { get; set; }

        protected BaseWBRequest(HttpClient httpClient, string baseUrl, WbContext wbContext) : base(httpClient, baseUrl)
        {
            WbContext = wbContext;
        }
    }
}
