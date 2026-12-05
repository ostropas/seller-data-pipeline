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
        private readonly string _groupId;

        public AdditionalInfo(string? id, string? groupId)
        {
            _id = id ?? "";
            _groupId = groupId ?? "";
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

        public void AddAdditionalGroupInfo(IEnumerable<IAdditionalModelGroupInfo> list)
        {
            foreach (var item in list)
            {
                AddAdditionalGroupInfo(item);
            }
        }

        public void AddAdditionalGroupInfo(IAdditionalModelGroupInfo info)
        {
            info.store_group = _groupId;
        }
    }
}
