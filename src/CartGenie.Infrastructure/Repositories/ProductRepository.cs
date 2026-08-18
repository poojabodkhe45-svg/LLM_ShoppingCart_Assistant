using CartGenie.Application.Common.Interfaces;
using CartGenie.Domain.Entities;
using CartGenie.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CartGenie.Infrastructure.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly CartGenieDbContext _dbContext;

    public ProductRepository(CartGenieDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await _dbContext.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.IsActive, cancellationToken);

    public async Task<IReadOnlyList<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0) return Array.Empty<Product>();

        return await _dbContext.Products.AsNoTracking()
            .Where(p => idList.Contains(p.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Products.AsNoTracking().Where(p => p.IsActive).ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> SearchAsync(
        string? searchTerm,
        string? category,
        string? brand,
        decimal? minPrice,
        decimal? maxPrice,
        string sortBy,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Products.AsNoTracking().Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            query = query.Where(p =>
                EF.Functions.Like(p.Name, $"%{term}%") ||
                EF.Functions.Like(p.Description, $"%{term}%") ||
                EF.Functions.Like(p.Category, $"%{term}%") ||
                EF.Functions.Like(p.Brand, $"%{term}%"));
        }

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);

        if (!string.IsNullOrWhiteSpace(brand))
            query = query.Where(p => p.Brand == brand);

        if (minPrice.HasValue)
            query = query.Where(p => p.Price >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(p => p.Price <= maxPrice.Value);

        query = sortBy switch
        {
            "price_asc" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "rating" => query.OrderByDescending(p => p.Rating),
            "newest" => query.OrderByDescending(p => p.CreatedAtUtc),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.Rating).ThenBy(p => p.Name)
        };

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((Math.Max(1, page) - 1) * Math.Max(1, pageSize))
            .Take(Math.Max(1, pageSize))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<string>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Products.AsNoTracking().Where(p => p.IsActive)
            .Select(p => p.Category).Distinct().OrderBy(c => c).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> GetBrandsAsync(CancellationToken cancellationToken = default) =>
        await _dbContext.Products.AsNoTracking().Where(p => p.IsActive)
            .Select(p => p.Brand).Distinct().OrderBy(b => b).ToListAsync(cancellationToken);

    public async Task UpdateEmbeddingAsync(int productId, float[] embedding, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null) return;

        product.EmbeddingCsv = string.Join(',', embedding.Select(f => f.ToString("G9")));
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
