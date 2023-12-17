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

        public StockCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<StockCommand> logger) : base(ozonApiClient, ozonContext, logger)
        { }

        public async Task Execute()
        {
            StockRequestModel requestModel = new StockRequestModel();
            requestModel.offset = 0;


            List<StockItemModel> items = new List<StockItemModel>();

            int maxCount = 100;
            while (true && maxCount-- > 0)
            {
                List<StockItemModel> res = await _apiClient.GetStocks(requestModel);
                if (res.Count == 0)
                {
                    break;
                }

                items.AddRange(res);
                requestModel.offset += 1000;
            }

            if (items.Count == 0)
            {
                _logger.LogError("Empty items");
                return;
            }

            foreach (var item in items) { 
                item.update_time = DateTime.UtcNow;
            }

            await _ozonContext.AddRangeAsync(items);
            await _ozonContext.SaveChangesAsync();
        }

        public void Dispose()
        {
        }
    }
}
