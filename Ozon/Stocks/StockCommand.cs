using MarketplaceAnalytics.ApiClients.Ozon;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Stocks
{
    internal class StockCommand : OzonBaseCommand, ICommand
    {

        public StockCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<StockCommand> logger, IAdditionalInfo additionalInfo) :
            base(ozonApiClient, ozonContext, logger, additionalInfo)
        { }

        public async Task Execute(CancellationToken cancellationToken)
        {
            int offset = 0;
            List<StockItemModel> items = new List<StockItemModel>();

            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                List<StockItemModel> res = await _apiClient.GetStocks<StockItemModel>(offset, cancellationToken);
                if (res.Count == 0)
                {
                    break;
                }

                items.AddRange(res);
                offset += 1000;
            }

            if (items.Count == 0)
            {
                _logger.LogError("Empty items");
                return;
            }

            _additionalInfo.AddAdditionalInfo(items.Cast<IAdditionalModelInfo>());

            await _ozonContext.AddRangeAsync(items, cancellationToken);
            await _ozonContext.SaveChangesAsync(cancellationToken);
        }

        public string GetGroup() => "OzonStock";
    }
}
