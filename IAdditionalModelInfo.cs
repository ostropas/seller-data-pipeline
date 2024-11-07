using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics
{
    public interface IAdditionalModelInfo
    {
        public DateTime update_time { get; set; }
        public string store_id { get; set; }
    }
    
    public interface IAdditionalModelGroupInfo { 
        public string store_group { get; set; }
    }
}
