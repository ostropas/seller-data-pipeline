using Microsoft.EntityFrameworkCore;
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
            if (orders.Count == 0)
            {
                return;
            }

            _additionalInfo.AddAdditionalInfo(orders);
            orders = _ozonContext.LastPerKey(orders, order => order.supply_order_id);
            string store = orders[0].store_id;
            List<long> supplyOrderIds = orders.Select(order => order.supply_order_id).ToList();
            // Orders stored before store_id existed have an empty one: they are matched too and get the store,
            // unless the store already has its own row for the order.
            Dictionary<long, OrderModel> stored = (await _ozonContext.OzonSupplyOrders
                    .Where(order => (order.store_id == store || order.store_id == "") && supplyOrderIds.Contains(order.supply_order_id))
                    .ToListAsync(cancellationToken))
                .GroupBy(order => order.supply_order_id)
                .ToDictionary(group => group.Key, group => group.OrderBy(order => order.store_id == "").First());

            List<OrderModel> newOrders = orders.Where(order => !stored.ContainsKey(order.supply_order_id)).ToList();
            await Parallel.ForEachAsync(
                newOrders,
                new ParallelOptions { MaxDegreeOfParallelism = MaxParallelItemRequests, CancellationToken = cancellationToken },
                async (order, token) => order.items = await LoadOrderItems(_apiClient, order.supply_order_id, token));

            foreach (OrderModel order in orders)
            {
                order.update_status_time = order.update_time;
                if (stored.TryGetValue(order.supply_order_id, out OrderModel? storedOrder))
                {
                    if (storedOrder.state != order.state)
                    {
                        storedOrder.state = order.state;
                        storedOrder.update_status_time = order.update_status_time;
                    }

                    storedOrder.update_time = order.update_time;
                    storedOrder.store_id = order.store_id;
                }
            }

            _ozonContext.OzonSupplyOrders.AddRange(newOrders);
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
