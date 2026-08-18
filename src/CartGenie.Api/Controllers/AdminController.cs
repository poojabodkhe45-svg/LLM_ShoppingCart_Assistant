using CartGenie.Application.Common.Interfaces;
using CartGenie.Domain.Entities;
using CartGenie.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CartGenie.Api.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly CartGenieDbContext _dbContext;
    private readonly IInventorySyncService _syncService;
    private readonly IVectorStore _vectorStore;

    public AdminController(
        CartGenieDbContext dbContext,
        IInventorySyncService syncService,
        IVectorStore vectorStore)
    {
        _dbContext = dbContext;
        _syncService = syncService;
        _vectorStore = vectorStore;
    }

    [HttpGet("products")]
    public async Task<ActionResult<List<Product>>> GetAllProducts(CancellationToken cancellationToken)
    {
        var products = await _dbContext.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
        return Ok(products);
    }

    [HttpPost("products/{id:int}/inventory")]
    public async Task<IActionResult> UpdateInventory(int id, [FromBody] UpdateInventoryRequest request, CancellationToken cancellationToken)
    {
        var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return NotFound($"Product with ID {id} not found.");
        }

        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;
        product.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);

        // Rebuild in-memory vector store in case active status changed
        var allActiveProducts = await _dbContext.Products
            .AsNoTracking()
            .Where(p => p.IsActive && !string.IsNullOrEmpty(p.EmbeddingCsv))
            .ToListAsync(cancellationToken);

        var vectorRecords = allActiveProducts
            .Select(p => new VectorRecord(p.Id, p.EmbeddingCsv!.Split(',').Select(float.Parse).ToArray()))
            .ToList();

        await _vectorStore.IndexAsync(vectorRecords, cancellationToken);

        return Ok(product);
    }

    [HttpGet("sync/config")]
    public async Task<ActionResult<InventorySyncConfigDto>> GetSyncConfig(CancellationToken cancellationToken)
    {
        var config = await _syncService.GetConfigAsync(cancellationToken);
        return Ok(config);
    }

    [HttpPost("sync/config")]
    public async Task<IActionResult> UpdateSyncConfig([FromBody] InventorySyncConfigDto config, CancellationToken cancellationToken)
    {
        await _syncService.UpdateConfigAsync(config, cancellationToken);
        return Ok();
    }

    [HttpPost("sync/test-connection")]
    public async Task<ActionResult<TestConnectionResult>> TestConnection([FromBody] TestConnectionRequest request, CancellationToken cancellationToken)
    {
        var success = await _syncService.TestConnectionAsync(request.ConnectionString, cancellationToken);
        return Ok(new TestConnectionResult(success));
    }

    [HttpPost("sync/run")]
    public async Task<ActionResult<SyncResultDto>> RunSync(CancellationToken cancellationToken)
    {
        var result = await _syncService.SyncAsync(cancellationToken);
        return Ok(result);
    }
}

public record UpdateInventoryRequest(decimal Price, int StockQuantity, bool IsActive);
public record TestConnectionRequest(string ConnectionString);
public record TestConnectionResult(bool Success);
