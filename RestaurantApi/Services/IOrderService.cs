using RestaurantApi.DTOs;
using RestaurantApi.Models;
using RestaurantApi.Repositories;

namespace RestaurantApi.Services
{
    public interface IOrderService
    {
        Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request);
        Task<OrderResponse> GetOrderByIdAsync(int orderId);
        Task<List<OrderResponse>> GetAllOrdersAsync();
        Task<List<OrderResponse>> GetOrdersByCustomerAsync(string customerEmail);
        Task<OrderResponse> UpdateOrderStatusAsync(int orderId, OrderStatus status);
        Task<bool> CancelOrderAsync(int orderId);
    }

    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepository;
        private readonly ILogger<OrderService> _logger;

        public OrderService(IOrderRepository orderRepository, ILogger<OrderService> logger)
        {
            _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request)
        {
            if (request == null || !request.Items.Any())
            {
                throw new ArgumentException("Order must contain at least one item.");
            }

            var order = new Order
            {
                CustomerName = request.CustomerName,
                CustomerEmail = request.CustomerEmail,
                Status = OrderStatus.Pending,
                Items = request.Items.Select(i => new OrderItem
                {
                    ItemName = i.ItemName,
                    Quantity = i.Quantity,
                    Price = i.Price
                }).ToList()
            };

            order.TotalAmount = order.Items.Sum(i => i.Subtotal);

            var createdOrder = await _orderRepository.CreateOrderAsync(order);
            _logger.LogInformation($"Order created successfully for customer {createdOrder.CustomerEmail}");

            return MapToResponse(createdOrder);
        }

        public async Task<OrderResponse> GetOrderByIdAsync(int orderId)
        {
            var order = await _orderRepository.GetOrderByIdAsync(orderId);
            if (order == null)
            {
                throw new KeyNotFoundException($"Order with ID {orderId} not found.");
            }

            return MapToResponse(order);
        }

        public async Task<List<OrderResponse>> GetAllOrdersAsync()
        {
            var orders = await _orderRepository.GetAllOrdersAsync();
            return orders.Select(MapToResponse).ToList();
        }

        public async Task<List<OrderResponse>> GetOrdersByCustomerAsync(string customerEmail)
        {
            if (string.IsNullOrWhiteSpace(customerEmail))
            {
                throw new ArgumentException("Customer email is required.");
            }

            var orders = await _orderRepository.GetOrdersByCustomerAsync(customerEmail);
            return orders.Select(MapToResponse).ToList();
        }

        public async Task<OrderResponse> UpdateOrderStatusAsync(int orderId, OrderStatus status)
        {
            var order = await _orderRepository.GetOrderByIdAsync(orderId);
            if (order == null)
            {
                throw new KeyNotFoundException($"Order with ID {orderId} not found.");
            }

            order.Status = status;
            var updatedOrder = await _orderRepository.UpdateOrderAsync(order);
            _logger.LogInformation($"Order {orderId} status updated to {status}");

            return MapToResponse(updatedOrder);
        }

        public async Task<bool> CancelOrderAsync(int orderId)
        {
            var order = await _orderRepository.GetOrderByIdAsync(orderId);
            if (order == null)
            {
                throw new KeyNotFoundException($"Order with ID {orderId} not found.");
            }

            if (order.Status == OrderStatus.Completed || order.Status == OrderStatus.Cancelled)
            {
                throw new InvalidOperationException($"Cannot cancel order with status {order.Status}.");
            }

            order.Status = OrderStatus.Cancelled;
            await _orderRepository.UpdateOrderAsync(order);
            _logger.LogInformation($"Order {orderId} cancelled successfully");

            return true;
        }

        private OrderResponse MapToResponse(Order order)
        {
            return new OrderResponse
            {
                Id = order.Id,
                CustomerName = order.CustomerName,
                CustomerEmail = order.CustomerEmail,
                OrderDate = order.OrderDate,
                Status = order.Status.ToString(),
                TotalAmount = order.TotalAmount,
                Items = order.Items.Select(i => new OrderItemResponse
                {
                    Id = i.Id,
                    ItemName = i.ItemName,
                    Quantity = i.Quantity,
                    Price = i.Price,
                    Subtotal = i.Subtotal
                }).ToList()
            };
        }
    }
}
