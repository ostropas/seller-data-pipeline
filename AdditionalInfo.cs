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
        private readonly TimeProvider _timeProvider;

        public AdditionalInfo(string? id, string? groupId, TimeProvider timeProvider)
        {
            _id = id ?? "";
            _groupId = groupId ?? "";
            _timeProvider = timeProvider;
        }

        // One timestamp for the whole batch, so a batch loaded around midnight still lands in one daily snapshot.
        public void AddAdditionalInfo(IEnumerable<IAdditionalModelInfo> list)
        {
            DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
            foreach (var item in list)
            {
                Stamp(item, now);
            }
        }

        public void AddAdditionalInfo(IAdditionalModelInfo info)
        {
            Stamp(info, _timeProvider.GetUtcNow().UtcDateTime);
        }

        private void Stamp(IAdditionalModelInfo info, DateTime now)
        {
            info.update_time = now;
            info.store_id = _id;
            if (info is IDailySnapshot snapshot)
            {
                snapshot.snapshot_date = DateOnly.FromDateTime(now);
            }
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
