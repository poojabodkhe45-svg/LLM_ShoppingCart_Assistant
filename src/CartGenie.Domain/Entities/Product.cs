namespace CartGenie.Domain.Entities;

/// <summary>
/// Core product catalog entity. The Embedding field stores the vector
/// representation used for semantic search (serialized as a comma-separated
/// string of floats so it can live in a plain SQL column without requiring
/// a vector-capable database engine).
/// </summary>
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string Features { get; set; } = string.Empty; // pipe-separated list
    public double Rating { get; set; }
    public int ReviewCount { get; set; }

    /// <summary>
    /// Comma-separated embedding vector. Nullable because embeddings are
    /// generated after initial seed insert (or lazily on first search).
    /// </summary>
    public string? EmbeddingCsv { get; set; }

    /// <summary>
    /// Mapped ID from an external database, if this product was synchronized.
    /// </summary>
    public int? ExternalId { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
