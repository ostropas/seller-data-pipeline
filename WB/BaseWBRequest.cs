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

        protected BaseWBRequest(HttpClient httpClient, WbContext wbContext) : base(httpClient)
        {
            WbContext = wbContext;
        }
    }
}
