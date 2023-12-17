using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Orders
{
    internal class OrderCommand : ICommand
    {
        private Func<HttpClient> HttpClient { get; set; }
        private OzonContext OzonContext { get; set; }
        private LogWriter LogWriter { get; set; }
        public OrderCommand(Func<HttpClient> httpClient, OzonContext ozonContext, LogWriter logWriter) { 
            HttpClient = httpClient;
            OzonContext = ozonContext;
            LogWriter = logWriter;
        }

        public void Dispose()
        {
        }

        public async Task Execute()
        {
            OrderSupplyRequestModel orderRequestModel = new OrderSupplyRequestModel();
            orderRequestModel.page_size = 100;
            orderRequestModel.page = 1;

            OrderSupplyRequest request = new OrderSupplyRequest(HttpClient, null, OzonContext, LogWriter);

            List<OrderModel> orders = new List<OrderModel>();

            int maxCount = 100;
            while (true && maxCount-- > 0) {
                JsonContent jsonContent = JsonContent.Create(orderRequestModel);
                request.UpdateHttpContent(jsonContent);
                await RequestHelper.TryRunRequest(request);
                OrderSupplyResponseModel res = request.Result;
                orders.AddRange(res.supply_orders);
                if (res.total_supply_orders_count == orders.Count) break;
                if (res.total_supply_orders_count - orders.Count < orderRequestModel.page_size)
                {
                    orderRequestModel.page_size = res.total_supply_orders_count - orders.Count;
                }
                orderRequestModel.page++;
            }

            List<Task> tasks = new List<Task>();
            List<OrderModel> newOrders = new List<OrderModel>();

            OzonContext.ExecuteOperation(() =>
            {

                foreach (OrderModel order in orders)
                {
                    OrderModel foundItem = OzonContext.OzonSupplyOrders.FirstOrDefault(x => x.supply_order_id == order.supply_order_id);
                    if (foundItem == null)
                    {
                        newOrders.Add(order);
                    }
                }
            });

            foreach (OrderModel order in newOrders)
            {
                tasks.Add(Task.Run(() => UpdateOrderItems(order)));
                await Task.Delay(100);
            }

            await Task.WhenAll(tasks);


            OzonContext.ExecuteOperation(() =>
            {
                List<OrderModel> newOrders = new List<OrderModel> ();
                foreach (OrderModel order in orders)
                {
                    order.update_time = DateTime.UtcNow;
                    order.update_status_time = order.update_time;
                    OrderModel foundItem = OzonContext.OzonSupplyOrders.FirstOrDefault(x => x.supply_order_id == order.supply_order_id);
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
                        newOrders.Add(order);
                    }
                }
                if (newOrders.Count > 0)
                {
                    OzonContext.OzonSupplyOrders.AddRange(newOrders);
                }
                OzonContext.SaveChanges();
            });

        }

        async Task UpdateOrderItems(OrderModel order)
        {
            OrderSupplyItemRequestModel itemRequestModel = new OrderSupplyItemRequestModel();
            itemRequestModel.page_size = 100;
            order.items = new();

            itemRequestModel.page = 1;
            itemRequestModel.supply_order_id = order.supply_order_id;
            int maxCount = 100;
            OrderSupplyItemRequest itemRequest = new OrderSupplyItemRequest(HttpClient, null, OzonContext, LogWriter);
            while (true && maxCount-- > 0) {
                JsonContent jsonContent = JsonContent.Create(itemRequestModel);
                itemRequest.UpdateHttpContent(jsonContent);
                await RequestHelper.TryRunRequest(itemRequest, 10, 50);
                OrderSupplyItemResponseModel res = itemRequest.Result;
                order.items.AddRange(res.items);

                if (res.total_items_count == order.items.Count) break;
                if (res.total_items_count - order.items.Count < itemRequestModel.page_size)
                {
                    itemRequestModel.page_size = res.total_items_count - order.items.Count;
                }
                itemRequestModel.page++;
            }
        }
    }
}
