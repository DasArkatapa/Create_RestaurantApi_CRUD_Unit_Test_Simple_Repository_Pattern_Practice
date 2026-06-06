using Xunit;
using Moq;
using RestaurantApi.Controllers;
using RestaurantApi.Services;
using RestaurantApi.DTOs;
using RestaurantApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace RestaurantApi.Tests.Controllers
{
    public class OrdersControllerTests
    {
        private readonly Mock<IOrderService> _mockOrderService;
        private readonly Mock<ILogger<OrdersController>> _mockLogger;
        private readonly OrdersController _controller;

        public OrdersControllerTests()
        {
            _mockOrderService = new Mock<IOrderService>();
            _mockLogger = new Mock<ILogger<OrdersController>>();
            _controller = new OrdersController(_mockOrderService.Object, _mockLogger.Object);
        }

        #region CreateOrder Tests

        [Fact]
        public async Task CreateOrder_WithValidRequest_ReturnsCreatedAtActionResult()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                CustomerName = "John Doe",
                CustomerEmail = "john@example.com",
                Items = new List<OrderItemDto>
                {
                    new OrderItemDto { ItemName = "Pizza", Quantity = 2, Price = 15.99m }
                }
            };

            var orderResponse = new OrderResponse
            {
                Id = 1,
                CustomerName = "John Doe",
                CustomerEmail = "john@example.com",
                OrderDate = DateTime.UtcNow,
                Status = "Pending",
                TotalAmount = 31.98m,
                Items = new List<OrderItemResponse>()
            };

            _mockOrderService.Setup(s => s.CreateOrderAsync(request))
                .ReturnsAsync(orderResponse);

            // Act
            var result = await _controller.CreateOrder(request);

            // Assert
            var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Equal(nameof(OrdersController.GetOrderById), createdResult.ActionName);
            Assert.Equal(orderResponse.Id, ((OrderResponse)createdResult.Value).Id);
            _mockOrderService.Verify(s => s.CreateOrderAsync(request), Times.Once);
        }

        [Fact]
        public async Task CreateOrder_WithArgumentException_ReturnsBadRequest()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                CustomerName = "Jane Doe",
                CustomerEmail = "jane@example.com",
                Items = new List<OrderItemDto>()
            };

            _mockOrderService.Setup(s => s.CreateOrderAsync(request))
                .ThrowsAsync(new ArgumentException("Order must contain at least one item."));

            // Act
            var result = await _controller.CreateOrder(request);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.NotNull(badRequestResult.Value);
            _mockOrderService.Verify(s => s.CreateOrderAsync(request), Times.Once);
        }

        [Fact]
        public async Task CreateOrder_WithException_ReturnsInternalServerError()
        {
            // Arrange
            var request = new CreateOrderRequest
            {
                CustomerName = "Test User",
                CustomerEmail = "test@example.com",
                Items = new List<OrderItemDto>
                {
                    new OrderItemDto { ItemName = "Burger", Quantity = 1, Price = 10.99m }
                }
            };

            _mockOrderService.Setup(s => s.CreateOrderAsync(request))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.CreateOrder(request);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(500, statusCodeResult.StatusCode);
            _mockOrderService.Verify(s => s.CreateOrderAsync(request), Times.Once);
        }

        #endregion

        #region GetOrderById Tests

        [Fact]
        public async Task GetOrderById_WithValidId_ReturnsOkResultWithOrder()
        {
            // Arrange
            var orderId = 1;
            var orderResponse = new OrderResponse
            {
                Id = orderId,
                CustomerName = "John Doe",
                CustomerEmail = "john@example.com",
                OrderDate = DateTime.UtcNow,
                Status = "Pending",
                TotalAmount = 25.99m,
                Items = new List<OrderItemResponse>()
            };

            _mockOrderService.Setup(s => s.GetOrderByIdAsync(orderId))
                .ReturnsAsync(orderResponse);

            // Act
            var result = await _controller.GetOrderById(orderId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var returnedOrder = Assert.IsType<OrderResponse>(okResult.Value);
            Assert.Equal(orderId, returnedOrder.Id);
            Assert.Equal("John Doe", returnedOrder.CustomerName);
            _mockOrderService.Verify(s => s.GetOrderByIdAsync(orderId), Times.Once);
        }

        [Fact]
        public async Task GetOrderById_WithNonExistentId_ReturnsNotFound()
        {
            // Arrange
            var orderId = 999;
            _mockOrderService.Setup(s => s.GetOrderByIdAsync(orderId))
                .ThrowsAsync(new KeyNotFoundException("Order not found"));

            // Act
            var result = await _controller.GetOrderById(orderId);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
            Assert.NotNull(notFoundResult.Value);
            _mockOrderService.Verify(s => s.GetOrderByIdAsync(orderId), Times.Once);
        }

        [Fact]
        public async Task GetOrderById_WithException_ReturnsInternalServerError()
        {
            // Arrange
            var orderId = 1;
            _mockOrderService.Setup(s => s.GetOrderByIdAsync(orderId))
                .ThrowsAsync(new Exception("Database connection failed"));

            // Act
            var result = await _controller.GetOrderById(orderId);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(500, statusCodeResult.StatusCode);
            _mockOrderService.Verify(s => s.GetOrderByIdAsync(orderId), Times.Once);
        }

        #endregion

        #region GetAllOrders Tests

        [Fact]
        public async Task GetAllOrders_ReturnsOkResultWithOrderList()
        {
            // Arrange
            var orders = new List<OrderResponse>
            {
                new OrderResponse
                {
                    Id = 1,
                    CustomerName = "Customer 1",
                    CustomerEmail = "customer1@example.com",
                    Status = "Pending",
                    TotalAmount = 50.00m
                },
                new OrderResponse
                {
                    Id = 2,
                    CustomerName = "Customer 2",
                    CustomerEmail = "customer2@example.com",
                    Status = "Completed",
                    TotalAmount = 75.00m
                }
            };

            _mockOrderService.Setup(s => s.GetAllOrdersAsync())
                .ReturnsAsync(orders);

            // Act
            var result = await _controller.GetAllOrders();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var returnedOrders = Assert.IsType<List<OrderResponse>>(okResult.Value);
            Assert.Equal(2, returnedOrders.Count);
            _mockOrderService.Verify(s => s.GetAllOrdersAsync(), Times.Once);
        }

        [Fact]
        public async Task GetAllOrders_WithEmptyList_ReturnsOkResultWithEmptyList()
        {
            // Arrange
            var orders = new List<OrderResponse>();
            _mockOrderService.Setup(s => s.GetAllOrdersAsync())
                .ReturnsAsync(orders);

            // Act
            var result = await _controller.GetAllOrders();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var returnedOrders = Assert.IsType<List<OrderResponse>>(okResult.Value);
            Assert.Empty(returnedOrders);
            _mockOrderService.Verify(s => s.GetAllOrdersAsync(), Times.Once);
        }

        [Fact]
        public async Task GetAllOrders_WithException_ReturnsInternalServerError()
        {
            // Arrange
            _mockOrderService.Setup(s => s.GetAllOrdersAsync())
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.GetAllOrders();

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(500, statusCodeResult.StatusCode);
            _mockOrderService.Verify(s => s.GetAllOrdersAsync(), Times.Once);
        }

        #endregion

        #region GetOrdersByCustomer Tests

        [Fact]
        public async Task GetOrdersByCustomer_WithValidEmail_ReturnsOkResultWithCustomerOrders()
        {
            // Arrange
            var email = "customer@example.com";
            var orders = new List<OrderResponse>
            {
                new OrderResponse
                {
                    Id = 1,
                    CustomerName = "Customer",
                    CustomerEmail = email,
                    Status = "Pending",
                    TotalAmount = 50.00m
                }
            };

            _mockOrderService.Setup(s => s.GetOrdersByCustomerAsync(email))
                .ReturnsAsync(orders);

            // Act
            var result = await _controller.GetOrdersByCustomer(email);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var returnedOrders = Assert.IsType<List<OrderResponse>>(okResult.Value);
            Assert.Single(returnedOrders);
            Assert.Equal(email, returnedOrders.First().CustomerEmail);
            _mockOrderService.Verify(s => s.GetOrdersByCustomerAsync(email), Times.Once);
        }

        [Fact]
        public async Task GetOrdersByCustomer_WithInvalidEmail_ReturnsBadRequest()
        {
            // Arrange
            var email = "invalid-email";
            _mockOrderService.Setup(s => s.GetOrdersByCustomerAsync(email))
                .ThrowsAsync(new ArgumentException("Invalid email format"));

            // Act
            var result = await _controller.GetOrdersByCustomer(email);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.NotNull(badRequestResult.Value);
            _mockOrderService.Verify(s => s.GetOrdersByCustomerAsync(email), Times.Once);
        }

        [Fact]
        public async Task GetOrdersByCustomer_WithException_ReturnsInternalServerError()
        {
            // Arrange
            var email = "customer@example.com";
            _mockOrderService.Setup(s => s.GetOrdersByCustomerAsync(email))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.GetOrdersByCustomer(email);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(500, statusCodeResult.StatusCode);
            _mockOrderService.Verify(s => s.GetOrdersByCustomerAsync(email), Times.Once);
        }

        #endregion

        #region UpdateOrderStatus Tests

        [Fact]
        public async Task UpdateOrderStatus_WithValidStatus_ReturnsOkResultWithUpdatedOrder()
        {
            // Arrange
            var orderId = 1;
            var request = new UpdateOrderStatusRequest { Status = "Confirmed" };
            var updatedOrder = new OrderResponse
            {
                Id = orderId,
                CustomerName = "John Doe",
                CustomerEmail = "john@example.com",
                Status = "Confirmed",
                TotalAmount = 50.00m
            };

            _mockOrderService.Setup(s => s.UpdateOrderStatusAsync(orderId, OrderStatus.Confirmed))
                .ReturnsAsync(updatedOrder);

            // Act
            var result = await _controller.UpdateOrderStatus(orderId, request);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var returnedOrder = Assert.IsType<OrderResponse>(okResult.Value);
            Assert.Equal("Confirmed", returnedOrder.Status);
            _mockOrderService.Verify(s => s.UpdateOrderStatusAsync(orderId, OrderStatus.Confirmed), Times.Once);
        }

        [Fact]
        public async Task UpdateOrderStatus_WithInvalidStatus_ReturnsBadRequest()
        {
            // Arrange
            var orderId = 1;
            var request = new UpdateOrderStatusRequest { Status = "InvalidStatus" };

            // Act
            var result = await _controller.UpdateOrderStatus(orderId, request);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.NotNull(badRequestResult.Value);
            _mockOrderService.Verify(s => s.UpdateOrderStatusAsync(It.IsAny<int>(), It.IsAny<OrderStatus>()), Times.Never);
        }

        [Fact]
        public async Task UpdateOrderStatus_WithNonExistentOrder_ReturnsNotFound()
        {
            // Arrange
            var orderId = 999;
            var request = new UpdateOrderStatusRequest { Status = "Confirmed" };
            _mockOrderService.Setup(s => s.UpdateOrderStatusAsync(orderId, OrderStatus.Confirmed))
                .ThrowsAsync(new KeyNotFoundException("Order not found"));

            // Act
            var result = await _controller.UpdateOrderStatus(orderId, request);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
            Assert.NotNull(notFoundResult.Value);
            _mockOrderService.Verify(s => s.UpdateOrderStatusAsync(orderId, OrderStatus.Confirmed), Times.Once);
        }

        [Fact]
        public async Task UpdateOrderStatus_WithException_ReturnsInternalServerError()
        {
            // Arrange
            var orderId = 1;
            var request = new UpdateOrderStatusRequest { Status = "Confirmed" };
            _mockOrderService.Setup(s => s.UpdateOrderStatusAsync(orderId, OrderStatus.Confirmed))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.UpdateOrderStatus(orderId, request);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(500, statusCodeResult.StatusCode);
            _mockOrderService.Verify(s => s.UpdateOrderStatusAsync(orderId, OrderStatus.Confirmed), Times.Once);
        }

        #endregion

        #region CancelOrder Tests

        [Fact]
        public async Task CancelOrder_WithValidId_ReturnsOkResult()
        {
            // Arrange
            var orderId = 1;
            _mockOrderService.Setup(s => s.CancelOrderAsync(orderId))
                .ReturnsAsync(true);

            // Act
            var result = await _controller.CancelOrder(orderId);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
            _mockOrderService.Verify(s => s.CancelOrderAsync(orderId), Times.Once);
        }

        [Fact]
        public async Task CancelOrder_WithNonExistentId_ReturnsNotFound()
        {
            // Arrange
            var orderId = 999;
            _mockOrderService.Setup(s => s.CancelOrderAsync(orderId))
                .ThrowsAsync(new KeyNotFoundException("Order not found"));

            // Act
            var result = await _controller.CancelOrder(orderId);

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result);
            Assert.NotNull(notFoundResult.Value);
            _mockOrderService.Verify(s => s.CancelOrderAsync(orderId), Times.Once);
        }

        [Fact]
        public async Task CancelOrder_WithAlreadyCancelledOrder_ReturnsBadRequest()
        {
            // Arrange
            var orderId = 1;
            _mockOrderService.Setup(s => s.CancelOrderAsync(orderId))
                .ThrowsAsync(new InvalidOperationException("Order is already cancelled"));

            // Act
            var result = await _controller.CancelOrder(orderId);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.NotNull(badRequestResult.Value);
            _mockOrderService.Verify(s => s.CancelOrderAsync(orderId), Times.Once);
        }

        [Fact]
        public async Task CancelOrder_WithException_ReturnsInternalServerError()
        {
            // Arrange
            var orderId = 1;
            _mockOrderService.Setup(s => s.CancelOrderAsync(orderId))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.CancelOrder(orderId);

            // Assert
            var statusCodeResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, statusCodeResult.StatusCode);
            _mockOrderService.Verify(s => s.CancelOrderAsync(orderId), Times.Once);
        }

        #endregion
    }
}
