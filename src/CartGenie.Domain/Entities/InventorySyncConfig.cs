namespace CartGenie.Domain.Entities;

public class InventorySyncConfig
{
    public int Id { get; set; }
    
    // Connection and table details
    public string ConnectionString { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public bool IsSyncEnabled { get; set; } = false;

    // Mapping details: maps target local Product properties to source SQL column names
    public string ColExternalId { get; set; } = "ExtId";
    public string ColName { get; set; } = "ExtName";
    public string ColDescription { get; set; } = "ExtDesc";
    public string ColCategory { get; set; } = "ExtCategory";
    public string ColBrand { get; set; } = "ExtBrand";
    public string ColPrice { get; set; } = "ExtPrice";
    public string ColStockQuantity { get; set; } = "ExtStockQuantity";
    public string ColImageUrl { get; set; } = "ExtImageUrl";
    public string ColFeatures { get; set; } = "ExtFeatures";
    public string ColRating { get; set; } = "ExtRating";
    public string ColReviewCount { get; set; } = "ExtReviewCount";

    public DateTime? LastSyncUtc { get; set; }
    public string? LastSyncStatus { get; set; }
}
