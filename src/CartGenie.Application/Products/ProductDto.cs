using CartGenie.Domain.Entities;

namespace CartGenie.Application.Products;

public record ProductDto(
    int Id,
    string Name,
    string Description,
    string Category,
    string Brand,
    decimal Price,
    int StockQuantity,
    string ImageUrl,
    List<string> Features,
    double Rating,
    int ReviewCount)
{
    public static ProductDto FromEntity(Product p) => new(
        p.Id,
        p.Name,
        p.Description,
        p.Category,
        p.Brand,
        p.Price,
        p.StockQuantity,
        p.ImageUrl,
        string.IsNullOrWhiteSpace(p.Features)
            ? new List<string>()
            : p.Features.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
        p.Rating,
        p.ReviewCount);
}

public record ProductSearchRequest(
    string? SearchTerm,
    string? Category,
    string? Brand,
    decimal? MinPrice,
    decimal? MaxPrice,
    string SortBy = "relevance",
    int Page = 1,
    int PageSize = 20);

public record ProductSearchResultDto(
    List<ProductDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    List<string> AvailableCategories,
    List<string> AvailableBrands);
