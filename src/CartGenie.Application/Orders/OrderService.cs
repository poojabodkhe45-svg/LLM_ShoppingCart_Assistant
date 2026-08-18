using CartGenie.Application.Common.Interfaces;
using CartGenie.Domain.Entities;

namespace CartGenie.Application.Orders;

public interface IOrderService
{
    Task<OrderDto> PlaceOrderAsync(string sessionId, PlaceOrderRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderDto>> GetOrderHistoryAsync(string sessionId, CancellationToken cancellationToken = default);
    Task<OrderDto?> GetOrderByIdAsync(int id, CancellationToken cancellationToken = default);
}

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ICartRepository _cartRepository;
    private readonly IProductRepository _productRepository;

    public OrderService(
        IOrderRepository orderRepository,
        ICartRepository cartRepository,
        IProductRepository productRepository)
    {
        _orderRepository = orderRepository;
        _cartRepository = cartRepository;
        _productRepository = productRepository;
    }

    public async Task<OrderDto> PlaceOrderAsync(string sessionId, PlaceOrderRequest request, CancellationToken cancellationToken = default)
    {
        var cart = await _cartRepository.GetOrCreateBySessionIdAsync(sessionId, cancellationToken);
        if (cart.Items.Count == 0)
        {
            throw new InvalidOperationException("Cannot place an order with an empty cart.");
        }

        var productIds = cart.Items.Select(i => i.ProductId).ToList();
        var products = (await _productRepository.GetByIdsAsync(productIds, cancellationToken))
            .ToDictionary(p => p.Id);

        decimal subtotal = 0;
        var orderItems = new List<OrderItem>();

        foreach (var cartItem in cart.Items)
        {
            if (!products.TryGetValue(cartItem.ProductId, out var product)) continue;

            // Check and update stock quantity dynamically!
            // Subtract the ordered quantity from the product inventory.
            product.StockQuantity = Math.Max(0, product.StockQuantity - cartItem.Quantity);
            
            var itemTotal = cartItem.UnitPriceSnapshot * cartItem.Quantity;
            subtotal += itemTotal;

            orderItems.Add(new OrderItem
            {
                ProductId = cartItem.ProductId,
                ProductName = product.Name,
                Quantity = cartItem.Quantity,
                UnitPrice = cartItem.UnitPriceSnapshot,
                TotalPrice = itemTotal,
                RecommendationReason = cartItem.RecommendationReason
            });
        }

        var tax = Math.Round(subtotal * 0.08m, 2); // 8% estimated tax
        var total = subtotal + tax;

        var order = new Order
        {
            SessionId = sessionId,
            CustomerName = request.CustomerName,
            Email = request.Email,
            ShippingAddress = request.ShippingAddress,
            BillingAddress = request.BillingAddress,
            PaymentMethod = request.PaymentMethod,
            Subtotal = subtotal,
            Tax = tax,
            Total = total,
            Status = "Completed", // Complete immediately for demo
            Items = orderItems
        };

        // Save order
        await _orderRepository.SaveAsync(order, cancellationToken);

        // Clear cart
        cart.Items.Clear();
        cart.UpdatedAtUtc = DateTime.UtcNow;
        await _cartRepository.SaveAsync(cart, cancellationToken);

        return ToDto(order, products);
    }

    public async Task<IReadOnlyList<OrderDto>> GetOrderHistoryAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var orders = await _orderRepository.GetBySessionIdAsync(sessionId, cancellationToken);
        var productIds = orders.SelectMany(o => o.Items.Select(i => i.ProductId)).Distinct().ToList();
        var products = (await _productRepository.GetByIdsAsync(productIds, cancellationToken))
            .ToDictionary(p => p.Id);

        return orders.Select(o => ToDto(o, products)).ToList();
    }

    public async Task<OrderDto?> GetOrderByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdAsync(id, cancellationToken);
        if (order is null) return null;

        var productIds = order.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = (await _productRepository.GetByIdsAsync(productIds, cancellationToken))
            .ToDictionary(p => p.Id);

        return ToDto(order, products);
    }

    private static OrderDto ToDto(Order order, Dictionary<int, Product> products)
    {
        var items = order.Items.Select(i => new OrderItemDto(
            i.Id,
            i.ProductId,
            i.ProductName,
            products.TryGetValue(i.ProductId, out var p) ? p.ImageUrl : "/images/products/placeholder.svg",
            i.Quantity,
            i.UnitPrice,
            i.TotalPrice,
            i.RecommendationReason
        )).ToList();

        return new OrderDto(
            order.Id,
            order.SessionId,
            order.CustomerName,
            order.Email,
            order.ShippingAddress,
            order.BillingAddress,
            order.PaymentMethod,
            order.Subtotal,
            order.Tax,
            order.Total,
            order.CreatedAtUtc,
            order.Status,
            items
        );
    }
}
