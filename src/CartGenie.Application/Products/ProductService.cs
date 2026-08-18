using CartGenie.Application.Common.Interfaces;

namespace CartGenie.Application.Products;

public interface IProductService
{
    Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<ProductDto>> GetRelatedAsync(int id, int count = 4, CancellationToken cancellationToken = default);
    Task<ProductSearchResultDto> SearchAsync(ProductSearchRequest request, CancellationToken cancellationToken = default);
}

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        return product is null ? null : ProductDto.FromEntity(product);
    }

    public async Task<List<ProductDto>> GetRelatedAsync(int id, int count = 4, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null) return new List<ProductDto>();

        var (items, _) = await _productRepository.SearchAsync(
            searchTerm: null,
            category: product.Category,
            brand: null,
            minPrice: null,
            maxPrice: null,
            sortBy: "relevance",
            page: 1,
            pageSize: count + 1,
            cancellationToken);

        return items.Where(p => p.Id != id).Take(count).Select(ProductDto.FromEntity).ToList();
    }

    public async Task<ProductSearchResultDto> SearchAsync(ProductSearchRequest request, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _productRepository.SearchAsync(
            request.SearchTerm,
            request.Category,
            request.Brand,
            request.MinPrice,
            request.MaxPrice,
            request.SortBy,
            request.Page,
            request.PageSize,
            cancellationToken);

        var categories = await _productRepository.GetCategoriesAsync(cancellationToken);
        var brands = await _productRepository.GetBrandsAsync(cancellationToken);

        return new ProductSearchResultDto(
            items.Select(ProductDto.FromEntity).ToList(),
            totalCount,
            request.Page,
            request.PageSize,
            categories.ToList(),
            brands.ToList());
    }
}
