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
        public OzonSettings OzonSettings { get; set; }
    }

    internal class WbSettings
    {
        public string AuthKey { get; set; }
        public string ConnectionString { get; set; }
        public string MpStatApiKey {  get; set; }
        public string AdvertApiKey {  get; set; }
    }

    internal class OzonSettings
    {
        public string ClientId { get; set; }
        public string ApiKey { get; set; }
        public string ConnectionString { get; set; }
    }
}
