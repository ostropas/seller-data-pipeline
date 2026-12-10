using MarketplaceAnalytics.ApiClients.Ozon;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Orders
{
    internal class OrderCommand : OzonBaseCommand, ICommand
    {
        private const int MaxParallelItemRequests = 4;
        private const int PageSize = 100;
        private const int MaxPages = 100;

        public OrderCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<OrderCommand> logger, IAdditionalInfo additionalInfo) : base(ozonApiClient, ozonContext, logger, additionalInfo)
        {
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            List<OrderModel> orders = await LoadOrders(_apiClient, cancellationToken);

            List<OrderModel> newOrders = new List<OrderModel>();

            foreach (OrderModel order in orders)
            {
                OrderModel? foundItem = _ozonContext.OzonSupplyOrders.FirstOrDefault(x => x.supply_order_id == order.supply_order_id);
                if (foundItem == null)
                {
                    newOrders.Add(order);
                }
            }

            await Parallel.ForEachAsync(
                newOrders,
                new ParallelOptions { MaxDegreeOfParallelism = MaxParallelItemRequests, CancellationToken = cancellationToken },
                async (order, token) => order.items = await LoadOrderItems(_apiClient, order.supply_order_id, token));

            List<OrderModel> ordersToDb = new List<OrderModel> ();
            foreach (OrderModel order in orders)
            {
                _additionalInfo.AddAdditionalInfo(order);
                order.update_status_time = order.update_time;
                OrderModel? foundItem = _ozonContext.OzonSupplyOrders.FirstOrDefault(x => x.supply_order_id == order.supply_order_id);
                if (foundItem != null )
                {
                    if (foundItem.state != order.state)
                    {
                        foundItem.state = order.state;
                        foundItem.update_status_time = order.update_status_time;
                    }
                    foundItem.update_time = order.update_time;
                } 
                else
                {
                    ordersToDb.Add(order);
                }
            }
            if (ordersToDb.Count > 0)
            {
                await _ozonContext.OzonSupplyOrders.AddRangeAsync(ordersToDb, cancellationToken);
            }
            await _ozonContext.SaveChangesAsync(cancellationToken);

        }

        internal static Task<List<OrderModel>> LoadOrders(OzonApiClient apiClient, CancellationToken cancellationToken) =>
            ReadAllPages("v1/supply-order/list", async (page, pageSize) =>
            {
                OrderSupplyResponseModel response = await apiClient.GetOrders(new OrderSupplyRequestModel { page = page, page_size = pageSize }, cancellationToken);
                return (response.supply_orders ?? [], response.total_supply_orders_count);
            }, cancellationToken);

        internal static Task<List<OrderItem>> LoadOrderItems(OzonApiClient apiClient, long supplyOrderId, CancellationToken cancellationToken) =>
            ReadAllPages($"v1/supply-order/items for supply order {supplyOrderId}", async (page, pageSize) =>
            {
                OrderSupplyItemResponseModel response = await apiClient.GetOrderItems(
                    new OrderSupplyItemRequestModel { page = page, page_size = pageSize, supply_order_id = supplyOrderId }, cancellationToken);
                return (response.items ?? [], response.total_items_count);
            }, cancellationToken);

        // Page N always starts after (N - 1) * PageSize rows, so the page size must not change between requests.
        private static async Task<List<TItem>> ReadAllPages<TItem>(
            string endpoint, Func<int, int, Task<(List<TItem> Items, int Total)>> readPage, CancellationToken cancellationToken)
        {
            List<TItem> all = [];
            for (int page = 1; page <= MaxPages; page++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                (List<TItem> items, int total) = await readPage(page, PageSize);
                if (total == 0 && items.Count > 0)
                {
                    throw new InvalidOperationException($"Ozon {endpoint} returned rows on page {page} without a total count");
                }

                all.AddRange(items);
                if (all.Count >= total)
                {
                    return all;
                }

                if (items.Count == 0)
                {
                    throw new InvalidOperationException(
                        $"Ozon {endpoint} returned an empty page {page} after {all.Count} of {total} rows");
                }
            }

            throw new InvalidOperationException($"Ozon {endpoint} has more than {MaxPages} pages of {PageSize} rows");
        }

        public string GetGroup() => "OzonOrder";
    }
}
