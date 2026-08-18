namespace CartGenie.Application.Common.Interfaces;

public record SyncResultDto(
    bool Success,
    int ItemsSynced,
    int ItemsUpdated,
    int ItemsInserted,
    string Message
);

public record InventorySyncConfigDto(
    string ConnectionString,
    string TableName,
    bool IsSyncEnabled,
    string ColExternalId,
    string ColName,
    string ColDescription,
    string ColCategory,
    string ColBrand,
    string ColPrice,
    string ColStockQuantity,
    string ColImageUrl,
    string ColFeatures,
    string ColRating,
    string ColReviewCount,
    DateTime? LastSyncUtc,
    string? LastSyncStatus
);

public interface IInventorySyncService
{
    Task<InventorySyncConfigDto> GetConfigAsync(CancellationToken cancellationToken = default);
    Task UpdateConfigAsync(InventorySyncConfigDto configDto, CancellationToken cancellationToken = default);
    Task<bool> TestConnectionAsync(string connectionString, CancellationToken cancellationToken = default);
    Task<SyncResultDto> SyncAsync(CancellationToken cancellationToken = default);
}
