using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics
{
    internal class Settings
    {
        public WbSettings WbSettings { get; set; }
    }

    internal class WbSettings
    {
        public string AuthKey { get; set; }
        public string ConnectionString { get; set; }
    }
}
