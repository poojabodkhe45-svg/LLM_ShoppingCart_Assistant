using CartGenie.Domain.Entities;
using CartEntity = CartGenie.Domain.Entities.Cart;

namespace CartGenie.Application.Common.Interfaces;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Product> Items, int TotalCount)> SearchAsync(
        string? searchTerm,
        string? category,
        string? brand,
        decimal? minPrice,
        decimal? maxPrice,
        string sortBy,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetBrandsAsync(CancellationToken cancellationToken = default);

    Task UpdateEmbeddingAsync(int productId, float[] embedding, CancellationToken cancellationToken = default);
}

public interface ICartRepository
{
    Task<CartEntity> GetOrCreateBySessionIdAsync(string sessionId, CancellationToken cancellationToken = default);
    Task SaveAsync(CartEntity cart, CancellationToken cancellationToken = default);
}

public interface IChatSessionRepository
{
    Task<ChatSession> GetOrCreateBySessionIdAsync(string sessionId, CancellationToken cancellationToken = default);
    Task SaveAsync(ChatSession session, CancellationToken cancellationToken = default);
}

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Order>> GetBySessionIdAsync(string sessionId, CancellationToken cancellationToken = default);
    Task SaveAsync(Order order, CancellationToken cancellationToken = default);
}
