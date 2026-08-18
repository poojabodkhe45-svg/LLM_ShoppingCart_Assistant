using CartGenie.Application.Common.Interfaces;
using CartGenie.Domain.Entities;
using CartGenie.Infrastructure.Persistence;
using CartGenie.Infrastructure.VectorStore;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CartGenie.Infrastructure.Services;

public class InventorySyncService : IInventorySyncService
{
    private readonly CartGenieDbContext _dbContext;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorStore _vectorStore;
    private readonly ILogger<InventorySyncService> _logger;

    public InventorySyncService(
        CartGenieDbContext dbContext,
        IEmbeddingService embeddingService,
        IVectorStore vectorStore,
        ILogger<InventorySyncService> logger)
    {
        _dbContext = dbContext;
        _embeddingService = embeddingService;
        _vectorStore = vectorStore;
        _logger = logger;
    }

    public async Task<InventorySyncConfigDto> GetConfigAsync(CancellationToken cancellationToken = default)
    {
        var config = await _dbContext.InventorySyncConfigs.FirstOrDefaultAsync(cancellationToken);
        if (config is null)
        {
            // Seed a default config if not present
            config = GetDefaultConfig();
            _dbContext.InventorySyncConfigs.Add(config);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return MapToDto(config);
    }

    public async Task UpdateConfigAsync(InventorySyncConfigDto configDto, CancellationToken cancellationToken = default)
    {
        var config = await _dbContext.InventorySyncConfigs.FirstOrDefaultAsync(cancellationToken);
        if (config is null)
        {
            config = new InventorySyncConfig();
            _dbContext.InventorySyncConfigs.Add(config);
        }

        config.ConnectionString = configDto.ConnectionString;
        config.TableName = configDto.TableName;
        config.IsSyncEnabled = configDto.IsSyncEnabled;
        config.ColExternalId = configDto.ColExternalId;
        config.ColName = configDto.ColName;
        config.ColDescription = configDto.ColDescription;
        config.ColCategory = configDto.ColCategory;
        config.ColBrand = configDto.ColBrand;
        config.ColPrice = configDto.ColPrice;
        config.ColStockQuantity = configDto.ColStockQuantity;
        config.ColImageUrl = configDto.ColImageUrl;
        config.ColFeatures = configDto.ColFeatures;
        config.ColRating = configDto.ColRating;
        config.ColReviewCount = configDto.ColReviewCount;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> TestConnectionAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed testing SQL connection string.");
            return false;
        }
    }

    public async Task<SyncResultDto> SyncAsync(CancellationToken cancellationToken = default)
    {
        var config = await _dbContext.InventorySyncConfigs.FirstOrDefaultAsync(cancellationToken);
        if (config is null)
        {
            config = GetDefaultConfig();
            _dbContext.InventorySyncConfigs.Add(config);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation("Starting Inventory SQL Sync against {TableName}...", config.TableName);

        try
        {
            using var connection = new SqlConnection(config.ConnectionString);
            await connection.OpenAsync(cancellationToken);

            var queryText = config.TableName.Trim();
            string selectSql;

            // If it starts with SELECT, treat it as a custom raw query, otherwise query all columns from the table
            if (queryText.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                selectSql = queryText;
            }
            else
            {
                selectSql = $@"
                    SELECT 
                        {config.ColExternalId} AS ExtId,
                        {config.ColName} AS ExtName,
                        {config.ColDescription} AS ExtDesc,
                        {config.ColCategory} AS ExtCategory,
                        {config.ColBrand} AS ExtBrand,
                        {config.ColPrice} AS ExtPrice,
                        {config.ColStockQuantity} AS ExtStock,
                        {config.ColImageUrl} AS ExtImageUrl,
                        {config.ColFeatures} AS ExtFeatures,
                        {config.ColRating} AS ExtRating,
                        {config.ColReviewCount} AS ExtReviewCount
                    FROM {config.TableName}";
            }

            using var command = new SqlCommand(selectSql, connection);
            using var reader = await command.ExecuteReaderAsync(cancellationToken);

            var extProducts = new List<ExternalProductRow>();

            while (await reader.ReadAsync(cancellationToken))
            {
                var idCol = HasColumn(reader, "ExtId") ? "ExtId" : (HasColumn(reader, config.ColExternalId) ? config.ColExternalId : null);
                var nameCol = HasColumn(reader, "ExtName") ? "ExtName" : (HasColumn(reader, config.ColName) ? config.ColName : null);
                var descCol = HasColumn(reader, "ExtDesc") ? "ExtDesc" : (HasColumn(reader, "ExtDescription") ? "ExtDescription" : (HasColumn(reader, config.ColDescription) ? config.ColDescription : null));
                var catCol = HasColumn(reader, "ExtCategory") ? "ExtCategory" : (HasColumn(reader, config.ColCategory) ? config.ColCategory : null);
                var brandCol = HasColumn(reader, "ExtBrand") ? "ExtBrand" : (HasColumn(reader, config.ColBrand) ? config.ColBrand : null);
                var priceCol = HasColumn(reader, "ExtPrice") ? "ExtPrice" : (HasColumn(reader, config.ColPrice) ? config.ColPrice : null);
                var stockCol = HasColumn(reader, "ExtStock") ? "ExtStock" : (HasColumn(reader, "ExtStockQuantity") ? "ExtStockQuantity" : (HasColumn(reader, config.ColStockQuantity) ? config.ColStockQuantity : null));
                var imgCol = HasColumn(reader, "ExtImageUrl") ? "ExtImageUrl" : (HasColumn(reader, config.ColImageUrl) ? config.ColImageUrl : null);
                var featCol = HasColumn(reader, "ExtFeatures") ? "ExtFeatures" : (HasColumn(reader, config.ColFeatures) ? config.ColFeatures : null);
                var rateCol = HasColumn(reader, "ExtRating") ? "ExtRating" : (HasColumn(reader, config.ColRating) ? config.ColRating : null);
                var revCol = HasColumn(reader, "ExtReviewCount") ? "ExtReviewCount" : (HasColumn(reader, config.ColReviewCount) ? config.ColReviewCount : null);

                var idVal = idCol != null ? reader[idCol] : DBNull.Value;
                var nameVal = nameCol != null ? reader[nameCol] : "";
                var descVal = descCol != null ? reader[descCol] : "";
                var catVal = catCol != null ? reader[catCol] : "";
                var brandVal = brandCol != null ? reader[brandCol] : "";
                var priceVal = priceCol != null ? reader[priceCol] : 0m;
                var stockVal = stockCol != null ? reader[stockCol] : 0;
                var imgVal = imgCol != null ? reader[imgCol] : "/images/products/placeholder.svg";
                var featVal = featCol != null ? reader[featCol] : "";
                var rateVal = rateCol != null ? reader[rateCol] : 0.0;
                var revVal = revCol != null ? reader[revCol] : 0;

                extProducts.Add(new ExternalProductRow(
                    Id: idVal != DBNull.Value ? Convert.ToInt32(idVal) : 0,
                    Name: nameVal?.ToString() ?? "",
                    Description: descVal?.ToString() ?? "",
                    Category: catVal?.ToString() ?? "",
                    Brand: brandVal?.ToString() ?? "",
                    Price: priceVal != DBNull.Value ? Convert.ToDecimal(priceVal) : 0m,
                    StockQuantity: stockVal != DBNull.Value ? Convert.ToInt32(stockVal) : 0,
                    ImageUrl: imgVal?.ToString() ?? "/images/products/placeholder.svg",
                    Features: featVal?.ToString() ?? "",
                    Rating: rateVal != DBNull.Value ? Convert.ToDouble(rateVal) : 0.0,
                    ReviewCount: revVal != DBNull.Value ? Convert.ToInt32(revVal) : 0
                ));
            }

            await reader.CloseAsync();

            int updatedCount = 0;
            int insertedCount = 0;

            var existingProducts = await _dbContext.Products.ToListAsync(cancellationToken);
            var productsToUpdateEmbedding = new List<Product>();

            foreach (var row in extProducts)
            {
                var existing = existingProducts.FirstOrDefault(p => p.ExternalId == row.Id) 
                               ?? existingProducts.FirstOrDefault(p => string.Equals(p.Name, row.Name, StringComparison.OrdinalIgnoreCase));

                if (existing is not null)
                {
                    // Track if metadata changed to know if we need to regenerate embeddings
                    bool textChanged = existing.Name != row.Name ||
                                      existing.Description != row.Description ||
                                      existing.Category != row.Category ||
                                      existing.Brand != row.Brand ||
                                      existing.Features != row.Features;

                    existing.ExternalId = row.Id;
                    existing.Name = row.Name;
                    existing.Description = row.Description;
                    existing.Category = row.Category;
                    existing.Brand = row.Brand;
                    existing.Price = row.Price;
                    existing.StockQuantity = row.StockQuantity;
                    existing.ImageUrl = row.ImageUrl;
                    existing.Features = row.Features;
                    existing.Rating = row.Rating;
                    existing.ReviewCount = row.ReviewCount;
                    existing.IsActive = true; // reactivate if previously inactive

                    if (textChanged || string.IsNullOrEmpty(existing.EmbeddingCsv))
                    {
                        existing.EmbeddingCsv = null; // force regeneration
                        productsToUpdateEmbedding.Add(existing);
                    }

                    updatedCount++;
                }
                else
                {
                    var newProduct = new Product
                    {
                        ExternalId = row.Id,
                        Name = row.Name,
                        Description = row.Description,
                        Category = row.Category,
                        Brand = row.Brand,
                        Price = row.Price,
                        StockQuantity = row.StockQuantity,
                        ImageUrl = row.ImageUrl,
                        Features = row.Features,
                        Rating = row.Rating,
                        ReviewCount = row.ReviewCount,
                        IsActive = true,
                        EmbeddingCsv = null
                    };

                    _dbContext.Products.Add(newProduct);
                    productsToUpdateEmbedding.Add(newProduct);
                    insertedCount++;
                }
            }

            // Save EF state so new products get generated IDs
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Generate embeddings for new or updated products
            if (productsToUpdateEmbedding.Count > 0)
            {
                _logger.LogInformation("Generating embeddings for {Count} synchronized products...", productsToUpdateEmbedding.Count);

                foreach (var product in productsToUpdateEmbedding)
                {
                    var textToEmbed = $"{product.Name} {product.Category} {product.Brand} {product.Description} {product.Features}";
                    var embedding = await _embeddingService.GenerateEmbeddingAsync(textToEmbed, cancellationToken);
                    product.EmbeddingCsv = string.Join(',', embedding.Select(f => f.ToString("G9")));
                }

                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            // Re-index the in-process vector store
            _logger.LogInformation("Rebuilding in-memory vector store index...");
            var allActiveProducts = await _dbContext.Products
                .AsNoTracking()
                .Where(p => p.IsActive && !string.IsNullOrEmpty(p.EmbeddingCsv))
                .ToListAsync(cancellationToken);

            var vectorRecords = allActiveProducts
                .Select(p => new VectorRecord(p.Id, p.EmbeddingCsv!.Split(',').Select(float.Parse).ToArray()))
                .ToList();

            await _vectorStore.IndexAsync(vectorRecords, cancellationToken);

            // Update status in config
            config.LastSyncUtc = DateTime.UtcNow;
            config.LastSyncStatus = $"Success: Synchronized {extProducts.Count} products ({insertedCount} new, {updatedCount} updated).";
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new SyncResultDto(true, extProducts.Count, updatedCount, insertedCount, config.LastSyncStatus);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Inventory sync failed.");
            config.LastSyncUtc = DateTime.UtcNow;
            config.LastSyncStatus = $"Error: {ex.Message}";
            await _dbContext.SaveChangesAsync(cancellationToken);
            return new SyncResultDto(false, 0, 0, 0, ex.Message);
        }
    }

    private static InventorySyncConfig GetDefaultConfig()
    {
        return new InventorySyncConfig
        {
            ConnectionString = "Server=(localdb)\\mssqllocaldb;Database=CartGenieDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True",
            TableName = "ExternalProducts",
            IsSyncEnabled = true,
            ColExternalId = "ExtId",
            ColName = "ExtName",
            ColDescription = "ExtDescription",
            ColCategory = "ExtCategory",
            ColBrand = "ExtBrand",
            ColPrice = "ExtPrice",
            ColStockQuantity = "ExtStockQuantity",
            ColImageUrl = "ExtImageUrl",
            ColFeatures = "ExtFeatures",
            ColRating = "ExtRating",
            ColReviewCount = "ExtReviewCount"
        };
    }

    private static InventorySyncConfigDto MapToDto(InventorySyncConfig config)
    {
        return new InventorySyncConfigDto(
            config.ConnectionString,
            config.TableName,
            config.IsSyncEnabled,
            config.ColExternalId,
            config.ColName,
            config.ColDescription,
            config.ColCategory,
            config.ColBrand,
            config.ColPrice,
            config.ColStockQuantity,
            config.ColImageUrl,
            config.ColFeatures,
            config.ColRating,
            config.ColReviewCount,
            config.LastSyncUtc,
            config.LastSyncStatus
        );
    }

    private record ExternalProductRow(
        int Id,
        string Name,
        string Description,
        string Category,
        string Brand,
        decimal Price,
        int StockQuantity,
        string ImageUrl,
        string Features,
        double Rating,
        int ReviewCount
    );

    private static bool HasColumn(SqlDataReader reader, string columnName)
    {
        for (int i = 0; i < reader.FieldCount; i++)
        {
            if (string.Equals(reader.GetName(i), columnName, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
