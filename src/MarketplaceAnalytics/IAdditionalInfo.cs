using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics
{
    public interface IAdditionalInfo
    {
        public void AddAdditionalInfo(IEnumerable<IAdditionalModelInfo> list);
        public void AddAdditionalInfo(IAdditionalModelInfo info);
    }
}
