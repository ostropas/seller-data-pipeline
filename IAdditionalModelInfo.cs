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

    // Snapshot tables keep one copy of each row per store and UTC day; a re-run on the same day replaces it.
    public interface IDailySnapshot
    {
        public DateOnly snapshot_date { get; set; }
    }
    
    public interface IAdditionalModelGroupInfo { 
        public string store_group { get; set; }
    }
}
