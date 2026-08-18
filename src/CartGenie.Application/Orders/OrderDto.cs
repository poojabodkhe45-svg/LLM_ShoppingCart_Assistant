namespace CartGenie.Application.Orders;

public record OrderDto(
    int Id,
    string SessionId,
    string CustomerName,
    string Email,
    string ShippingAddress,
    string BillingAddress,
    string PaymentMethod,
    decimal Subtotal,
    decimal Tax,
    decimal Total,
    DateTime CreatedAtUtc,
    string Status,
    List<OrderItemDto> Items
);

public record OrderItemDto(
    int Id,
    int ProductId,
    string ProductName,
    string ImageUrl,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    string? RecommendationReason
);

public record PlaceOrderRequest(
    string CustomerName,
    string Email,
    string ShippingAddress,
    string BillingAddress,
    string PaymentMethod
);
