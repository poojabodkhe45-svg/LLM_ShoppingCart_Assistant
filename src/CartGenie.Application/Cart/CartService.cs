using CartGenie.Application.Common.Interfaces;
using CartEntity = CartGenie.Domain.Entities.Cart;

namespace CartGenie.Application.Cart;

public interface ICartService
{
    Task<CartDto> GetCartAsync(string sessionId, CancellationToken cancellationToken = default);
    Task<CartDto> AddItemAsync(string sessionId, AddToCartRequest request, CancellationToken cancellationToken = default);
    Task<CartDto> AddItemsAsync(string sessionId, IReadOnlyList<AddToCartRequest> items, CancellationToken cancellationToken = default);
    Task<CartDto> UpdateItemAsync(string sessionId, UpdateCartItemRequest request, CancellationToken cancellationToken = default);
    Task<CartDto> RemoveItemAsync(string sessionId, int productId, CancellationToken cancellationToken = default);
}

public class CartService : ICartService
{
    private readonly ICartRepository _cartRepository;
    private readonly IProductRepository _productRepository;

    public CartService(ICartRepository cartRepository, IProductRepository productRepository)
    {
        _cartRepository = cartRepository;
        _productRepository = productRepository;
    }

    public async Task<CartDto> GetCartAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var cart = await _cartRepository.GetOrCreateBySessionIdAsync(sessionId, cancellationToken);
        return await ToDto(cart, cancellationToken);
    }

    public async Task<CartDto> AddItemAsync(string sessionId, AddToCartRequest request, CancellationToken cancellationToken = default)
        => await AddItemsAsync(sessionId, new[] { request }, cancellationToken);

    public async Task<CartDto> AddItemsAsync(string sessionId, IReadOnlyList<AddToCartRequest> items, CancellationToken cancellationToken = default)
    {
        if (items.Count == 0) return await GetCartAsync(sessionId, cancellationToken);

        var cart = await _cartRepository.GetOrCreateBySessionIdAsync(sessionId, cancellationToken);
        var products = await _productRepository.GetByIdsAsync(items.Select(i => i.ProductId), cancellationToken);
        var productLookup = products.ToDictionary(p => p.Id);

        foreach (var request in items)
        {
            if (!productLookup.TryGetValue(request.ProductId, out var product)) continue;
            if (request.Quantity <= 0) continue;

            var existing = cart.Items.FirstOrDefault(i => i.ProductId == request.ProductId);
            if (existing is not null)
            {
                existing.Quantity += request.Quantity;
                if (request.RecommendationReason is not null)
                    existing.RecommendationReason = request.RecommendationReason;
            }
            else
            {
                cart.Items.Add(new CartGenie.Domain.Entities.CartItem
                {
                    ProductId = product.Id,
                    Quantity = request.Quantity,
                    UnitPriceSnapshot = product.Price,
                    RecommendationReason = request.RecommendationReason
                });
            }
        }

        cart.UpdatedAtUtc = DateTime.UtcNow;
        await _cartRepository.SaveAsync(cart, cancellationToken);
        return await ToDto(cart, cancellationToken);
    }

    public async Task<CartDto> UpdateItemAsync(string sessionId, UpdateCartItemRequest request, CancellationToken cancellationToken = default)
    {
        var cart = await _cartRepository.GetOrCreateBySessionIdAsync(sessionId, cancellationToken);
        var item = cart.Items.FirstOrDefault(i => i.ProductId == request.ProductId);

        if (item is not null)
        {
            if (request.Quantity <= 0)
                cart.Items.Remove(item);
            else
                item.Quantity = request.Quantity;
        }

        cart.UpdatedAtUtc = DateTime.UtcNow;
        await _cartRepository.SaveAsync(cart, cancellationToken);
        return await ToDto(cart, cancellationToken);
    }

    public async Task<CartDto> RemoveItemAsync(string sessionId, int productId, CancellationToken cancellationToken = default)
    {
        var cart = await _cartRepository.GetOrCreateBySessionIdAsync(sessionId, cancellationToken);
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        if (item is not null) cart.Items.Remove(item);

        cart.UpdatedAtUtc = DateTime.UtcNow;
        await _cartRepository.SaveAsync(cart, cancellationToken);
        return await ToDto(cart, cancellationToken);
    }

    private async Task<CartDto> ToDto(CartEntity cart, CancellationToken cancellationToken)
    {
        if (cart.Items.Count == 0)
            return CartDto.Build(cart.Id, new List<CartItemDto>());

        var products = await _productRepository.GetByIdsAsync(cart.Items.Select(i => i.ProductId), cancellationToken);
        var productLookup = products.ToDictionary(p => p.Id);

        var itemDtos = cart.Items
            .Where(i => productLookup.ContainsKey(i.ProductId))
            .Select(i =>
            {
                var product = productLookup[i.ProductId];
                return new CartItemDto(
                    i.Id,
                    product.Id,
                    product.Name,
                    product.ImageUrl,
                    i.UnitPriceSnapshot,
                    i.Quantity,
                    i.UnitPriceSnapshot * i.Quantity,
                    i.RecommendationReason);
            })
            .ToList();

        return CartDto.Build(cart.Id, itemDtos);
    }
}
