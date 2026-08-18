using CartGenie.Application.Orders;
using Microsoft.AspNetCore.Mvc;

namespace CartGenie.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> PlaceOrder([FromBody] PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        var sessionId = SessionIdResolver.Resolve(Request);
        try
        {
            var order = await _orderService.PlaceOrderAsync(sessionId, request, cancellationToken);
            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetOrderHistory(CancellationToken cancellationToken)
    {
        var sessionId = SessionIdResolver.Resolve(Request);
        var orders = await _orderService.GetOrderHistoryAsync(sessionId, cancellationToken);
        return Ok(orders);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetOrderById(int id, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetOrderByIdAsync(id, cancellationToken);
        if (order is null)
        {
            return NotFound($"Order with ID {id} not found.");
        }
        return Ok(order);
    }
}
