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

        public OrderCommand(OzonApiClient ozonApiClient, OzonContext ozonContext, ILogger<OrderCommand> logger, IAdditionalInfo additionalInfo) : base(ozonApiClient, ozonContext, logger, additionalInfo)
        {
        }

        public async Task Execute(CancellationToken cancellationToken)
        {
            OrderSupplyRequestModel orderRequestModel = new OrderSupplyRequestModel();
            orderRequestModel.page_size = 100;
            orderRequestModel.page = 1;

            List<OrderModel> orders = new List<OrderModel>();

            int maxCount = 100;
            while (true && maxCount-- > 0) {
                cancellationToken.ThrowIfCancellationRequested();
                OrderSupplyResponseModel res = await _apiClient.GetOrders(orderRequestModel);
                orders.AddRange(res.supply_orders);
                if (res.total_supply_orders_count == orders.Count) break;
                if (res.total_supply_orders_count - orders.Count < orderRequestModel.page_size)
                {
                    orderRequestModel.page_size = res.total_supply_orders_count - orders.Count;
                }
                orderRequestModel.page++;
            }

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
                async (order, token) => await UpdateOrderItems(order, token));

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

        async Task UpdateOrderItems(OrderModel order, CancellationToken cancellationToken)
        {
            OrderSupplyItemRequestModel itemRequestModel = new OrderSupplyItemRequestModel();
            itemRequestModel.page_size = 100;
            order.items = new();

            itemRequestModel.page = 1;
            itemRequestModel.supply_order_id = order.supply_order_id;
            int maxCount = 100;
            while (true && maxCount-- > 0) {
                cancellationToken.ThrowIfCancellationRequested();
                OrderSupplyItemResponseModel res = await _apiClient.GetOrderItems(itemRequestModel);
                order.items.AddRange(res.items);

                if (res.total_items_count == order.items.Count) break;
                if (res.total_items_count - order.items.Count < itemRequestModel.page_size)
                {
                    itemRequestModel.page_size = res.total_items_count - order.items.Count;
                }
                itemRequestModel.page++;
            }
        }
        public string GetGroup() => "OzonOrder";
    }
}
