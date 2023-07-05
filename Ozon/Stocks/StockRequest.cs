using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Stocks
{
    internal class StockRequest : BaseOzonPostRequest<StockModel>
    {
        public StockRequest(HttpClient httpClient, HttpContent? httpContent, OzonContext wbContext) : base(httpClient, httpContent, wbContext)
        {
        }

        protected override void AfterRequest(StockModel response)
        {
            throw new NotImplementedException();
        }

        protected override string Url()
        {
            throw new NotImplementedException();
        }
    }
}
