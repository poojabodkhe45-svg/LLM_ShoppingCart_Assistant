using CartGenie.Application.Products;
using Microsoft.AspNetCore.Mvc;

namespace CartGenie.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    /// <summary>
    /// Product Listing Page data: search term, category/brand/price filters,
    /// sorting, and pagination, plus the available filter facets.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ProductSearchResultDto>> Search(
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery] string? brand,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string sortBy = "relevance",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _productService.SearchAsync(
            new ProductSearchRequest(search, category, brand, minPrice, maxPrice, sortBy, page, pageSize),
            cancellationToken);

        return Ok(result);
    }

    /// <summary>Product Details Page data for a single product.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetByIdAsync(id, cancellationToken);
        return product is null ? NotFound() : Ok(product);
    }

    /// <summary>Related products shown on the Product Details Page.</summary>
    [HttpGet("{id:int}/related")]
    public async Task<ActionResult<List<ProductDto>>> GetRelated(int id, CancellationToken cancellationToken)
    {
        var related = await _productService.GetRelatedAsync(id, 4, cancellationToken);
        return Ok(related);
    }
}
