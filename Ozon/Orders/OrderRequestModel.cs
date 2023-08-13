using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Orders
{
    public class OrderSupplyRequestModel
    {
       public int page { get; set; } 
       public int page_size { get; set; } 
    }

    public class OrderSupplyItemRequestModel
    {
       public int page { get; set; } 
       public int page_size { get; set; } 
       public long supply_order_id { get; set; }
    }
}
