using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics
{
    internal class AdditionalInfo : IAdditionalInfo
    {
        private readonly string _id;

        public AdditionalInfo(string id)
        {
            _id = id ?? "";
        }


        public void AddAdditionalInfo(IEnumerable<IAdditionalModelInfo> list)
        {
            foreach (var item in list)
            {
                AddAdditionalInfo(item);
            }
        }

        public void AddAdditionalInfo(IAdditionalModelInfo info)
        {
            info.update_time = DateTime.UtcNow;
            info.store_id = _id;
        }
    }
}
