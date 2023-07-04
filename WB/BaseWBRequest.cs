using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.WB
{
    internal abstract class BaseWBRequest<T> : BaseRequest<T>
    {
        protected string BaseURL => "https://statistics-api.wildberries.ru/";
        protected override void CreateRequest(HttpClient httpClient)
        {
        }
    }
}
