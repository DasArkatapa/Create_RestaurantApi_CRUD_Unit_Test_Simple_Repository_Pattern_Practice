using Microsoft.AspNetCore.Mvc;
using RestaurantApi.DTOs;
using RestaurantApi.Models;
using RestaurantApi.Services;

namespace RestaurantApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(IOrderService orderService, ILogger<OrdersController> logger)
        {
            _orderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Create a new order
        /// </summary>
        /// <param name="request">Order details</param>
        /// <returns>Created order</returns>
        [HttpPost]
        public async Task<ActionResult<OrderResponse>> CreateOrder([FromBody] CreateOrderRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var orderResponse = await _orderService.CreateOrderAsync(request);
                return CreatedAtAction(nameof(GetOrderById), new { id = orderResponse.Id }, orderResponse);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid order request");
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating order");
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while creating the order." });
            }
        }

        /// <summary>
        /// Get order by ID
        /// </summary>
        /// <param name="id">Order ID</param>
        /// <returns>Order details</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<OrderResponse>> GetOrderById(int id)
        {
            try
            {
                var order = await _orderService.GetOrderByIdAsync(id);
                return Ok(order);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, $"Order with ID {id} not found");
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving order {id}");
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving the order." });
            }
        }

        /// <summary>
        /// Get all orders
        /// </summary>
        /// <returns>List of all orders</returns>
        [HttpGet]
        public async Task<ActionResult<List<OrderResponse>>> GetAllOrders()
        {
            try
            {
                var orders = await _orderService.GetAllOrdersAsync();
                return Ok(orders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all orders");
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving orders." });
            }
        }

        /// <summary>
        /// Get orders by customer email
        /// </summary>
        /// <param name="email">Customer email</param>
        /// <returns>List of orders for the customer</returns>
        [HttpGet("customer/{email}")]
        public async Task<ActionResult<List<OrderResponse>>> GetOrdersByCustomer(string email)
        {
            try
            {
                var orders = await _orderService.GetOrdersByCustomerAsync(email);
                return Ok(orders);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid customer email");
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving orders for customer {email}");
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving customer orders." });
            }
        }

        /// <summary>
        /// Update order status
        /// </summary>
        /// <param name="id">Order ID</param>
        /// <param name="status">New status</param>
        /// <returns>Updated order</returns>
        [HttpPut("{id}/status")]
        public async Task<ActionResult<OrderResponse>> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusRequest request)
        {
            try
            {
                if (!Enum.TryParse<OrderStatus>(request.Status, true, out var status))
                {
                    return BadRequest(new { message = "Invalid order status." });
                }

                var updatedOrder = await _orderService.UpdateOrderStatusAsync(id, status);
                return Ok(updatedOrder);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, $"Order with ID {id} not found");
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating order {id}");
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while updating the order." });
            }
        }

        /// <summary>
        /// Cancel an order
        /// </summary>
        /// <param name="id">Order ID</param>
        /// <returns>Success message</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> CancelOrder(int id)
        {
            try
            {
                await _orderService.CancelOrderAsync(id);
                return Ok(new { message = "Order cancelled successfully." });
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, $"Order with ID {id} not found");
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, $"Cannot cancel order {id}");
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error cancelling order {id}");
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while cancelling the order." });
            }
        }
    }

    public class UpdateOrderStatusRequest
    {
        public string Status { get; set; }
    }
}
