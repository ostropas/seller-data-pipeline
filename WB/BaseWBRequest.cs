using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB
{
    internal abstract class BaseWBRequest<T> : BaseGetRequest<T>
    {
        protected BaseWBRequest(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl)
        {
        }

    }
}
