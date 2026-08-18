using CartGenie.Application.Cart;
using Microsoft.AspNetCore.Mvc;

namespace CartGenie.Api.Controllers;

[ApiController]
[Route("api/cart")]
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    [HttpGet]
    public async Task<ActionResult<CartDto>> GetCart(CancellationToken cancellationToken)
    {
        var sessionId = SessionIdResolver.Resolve(Request);
        return Ok(await _cartService.GetCartAsync(sessionId, cancellationToken));
    }

    [HttpPost("add")]
    public async Task<ActionResult<CartDto>> Add([FromBody] AddToCartRequest request, CancellationToken cancellationToken)
    {
        var sessionId = SessionIdResolver.Resolve(Request);
        return Ok(await _cartService.AddItemAsync(sessionId, request, cancellationToken));
    }

    /// <summary>
    /// Bulk add - used by the "Add All To Cart" / "Add Selected To Cart"
    /// buttons in the AI assistant chat panel.
    /// </summary>
    [HttpPost("add-multiple")]
    public async Task<ActionResult<CartDto>> AddMultiple([FromBody] AddMultipleToCartRequest request, CancellationToken cancellationToken)
    {
        var sessionId = SessionIdResolver.Resolve(Request);
        return Ok(await _cartService.AddItemsAsync(sessionId, request.Items, cancellationToken));
    }

    [HttpPost("update")]
    public async Task<ActionResult<CartDto>> Update([FromBody] UpdateCartItemRequest request, CancellationToken cancellationToken)
    {
        var sessionId = SessionIdResolver.Resolve(Request);
        return Ok(await _cartService.UpdateItemAsync(sessionId, request, cancellationToken));
    }

    [HttpPost("remove")]
    public async Task<ActionResult<CartDto>> Remove([FromBody] RemoveFromCartRequest request, CancellationToken cancellationToken)
    {
        var sessionId = SessionIdResolver.Resolve(Request);
        return Ok(await _cartService.RemoveItemAsync(sessionId, request.ProductId, cancellationToken));
    }
}
