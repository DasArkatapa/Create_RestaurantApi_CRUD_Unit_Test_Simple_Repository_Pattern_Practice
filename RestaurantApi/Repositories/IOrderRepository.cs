using RestaurantApi.Models;

namespace RestaurantApi.Repositories
{
    public interface IOrderRepository
    {
        Task<Order> CreateOrderAsync(Order order);
        Task<Order> GetOrderByIdAsync(int orderId);
        Task<List<Order>> GetAllOrdersAsync();
        Task<List<Order>> GetOrdersByCustomerAsync(string customerEmail);
        Task<Order> UpdateOrderAsync(Order order);
        Task<bool> DeleteOrderAsync(int orderId);
    }

    public class OrderRepository : IOrderRepository
    {
        // In-memory storage for demonstration purposes
        private static List<Order> _orders = new List<Order>();
        private static int _orderIdCounter = 1;
        private static int _itemIdCounter = 1;

        public Task<Order> CreateOrderAsync(Order order)
        {
            order.Id = _orderIdCounter++;
            order.OrderDate = DateTime.UtcNow;

            foreach (var item in order.Items)
            {
                item.Id = _itemIdCounter++;
                item.OrderId = order.Id;
            }

            _orders.Add(order);
            return Task.FromResult(order);
        }

        public Task<Order> GetOrderByIdAsync(int orderId)
        {
            var order = _orders.FirstOrDefault(o => o.Id == orderId);
            return Task.FromResult(order);
        }

        public Task<List<Order>> GetAllOrdersAsync()
        {
            return Task.FromResult(_orders.ToList());
        }

        public Task<List<Order>> GetOrdersByCustomerAsync(string customerEmail)
        {
            var orders = _orders.Where(o => o.CustomerEmail == customerEmail).ToList();
            return Task.FromResult(orders);
        }

        public Task<Order> UpdateOrderAsync(Order order)
        {
            var existingOrder = _orders.FirstOrDefault(o => o.Id == order.Id);
            if (existingOrder != null)
            {
                existingOrder.Status = order.Status;
                existingOrder.TotalAmount = order.TotalAmount;
            }
            return Task.FromResult(order);
        }

        public Task<bool> DeleteOrderAsync(int orderId)
        {
            var order = _orders.FirstOrDefault(o => o.Id == orderId);
            if (order != null)
            {
                _orders.Remove(order);
                return Task.FromResult(true);
            }
            return Task.FromResult(false);
        }
    }
}
