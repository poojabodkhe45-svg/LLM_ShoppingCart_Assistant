namespace CartGenie.Application.Cart;

public record CartItemDto(
    int Id,
    int ProductId,
    string Name,
    string ImageUrl,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    string? RecommendationReason);

public record CartDto(
    int CartId,
    List<CartItemDto> Items,
    decimal Subtotal,
    decimal EstimatedTax,
    decimal EstimatedTotal,
    int ItemCount)
{
    private const decimal TaxRate = 0.08m;

    public static CartDto Build(int cartId, List<CartItemDto> items)
    {
        var subtotal = items.Sum(i => i.LineTotal);
        var tax = Math.Round(subtotal * TaxRate, 2);
        return new CartDto(cartId, items, subtotal, tax, subtotal + tax, items.Sum(i => i.Quantity));
    }
}

public record AddToCartRequest(int ProductId, int Quantity, string? RecommendationReason = null);

public record AddMultipleToCartRequest(List<AddToCartRequest> Items);

public record UpdateCartItemRequest(int ProductId, int Quantity);

public record RemoveFromCartRequest(int ProductId);
