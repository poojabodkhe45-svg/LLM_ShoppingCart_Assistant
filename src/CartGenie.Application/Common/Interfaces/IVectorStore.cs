namespace CartGenie.Application.Common.Interfaces;

/// <summary>
/// Abstraction over the vector similarity search engine. The Infrastructure
/// implementation (InMemoryCosineVectorStore) keeps all product embeddings
/// in memory and computes cosine similarity directly - no external vector
/// database process (Qdrant/Pinecone) required to run the app.
///
/// This interface is intentionally small so swapping in a real vector DB
/// later (e.g. QdrantVectorStore) is a single new class + one DI line.
/// </summary>
public interface IVectorStore
{
    /// <summary>
    /// (Re)loads the in-memory index from the product catalog. Call this on
    /// startup and after any product embedding changes.
    /// </summary>
    Task IndexAsync(IReadOnlyList<VectorRecord> records, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the top-k most similar products to the query embedding,
    /// ordered by descending similarity.
    /// </summary>
    Task<IReadOnlyList<VectorSearchHit>> SearchAsync(float[] queryEmbedding, int topK, CancellationToken cancellationToken = default);

    bool IsIndexed { get; }
}

public record VectorRecord(int ProductId, float[] Embedding);

public record VectorSearchHit(int ProductId, double Score);
