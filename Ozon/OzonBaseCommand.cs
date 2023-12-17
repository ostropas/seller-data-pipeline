using MarketplaceAnalytics.ApiClients.Ozon;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon
{
    public class OzonBaseCommand
    {
        protected readonly OzonApiClient _apiClient;
        protected readonly OzonContext _ozonContext;
        protected readonly ILogger _logger;

        public OzonBaseCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger logger)
        {
            _apiClient = ozonApiClient;
            _ozonContext = ozonContext;
            _logger = logger;
        }
    }
}
