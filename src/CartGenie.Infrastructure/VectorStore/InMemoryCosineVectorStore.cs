using System.Collections.Concurrent;
using CartGenie.Application.Common.Interfaces;

namespace CartGenie.Infrastructure.VectorStore;

/// <summary>
/// A simple, fully in-process vector store. Holds every product embedding
/// in memory and computes cosine similarity directly against the query
/// vector. This is intentionally simple - it's O(n) per search, which is
/// completely fine for a catalog of dozens-to-low-thousands of products,
/// and means the whole app runs with zero extra infrastructure (no Qdrant
/// container, no Pinecone account).
///
/// Swap-out path: implement IVectorStore against a real vector database
/// (e.g. QdrantVectorStore) and change one line in DependencyInjection.cs.
/// Nothing else in the app needs to change.
/// </summary>
public class InMemoryCosineVectorStore : IVectorStore
{
    private readonly ConcurrentDictionary<int, float[]> _index = new();

    public bool IsIndexed => !_index.IsEmpty;

    public Task IndexAsync(IReadOnlyList<VectorRecord> records, CancellationToken cancellationToken = default)
    {
        _index.Clear();
        foreach (var record in records)
        {
            _index[record.ProductId] = record.Embedding;
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<VectorSearchHit>> SearchAsync(float[] queryEmbedding, int topK, CancellationToken cancellationToken = default)
    {
        var results = new List<VectorSearchHit>(_index.Count);

        foreach (var (productId, embedding) in _index)
        {
            var score = CosineSimilarity(queryEmbedding, embedding);
            results.Add(new VectorSearchHit(productId, score));
        }

        IReadOnlyList<VectorSearchHit> top = results
            .OrderByDescending(r => r.Score)
            .Take(topK)
            .ToList();

        return Task.FromResult(top);
    }

    private static double CosineSimilarity(float[] a, float[] b)
    {
        var length = Math.Min(a.Length, b.Length);
        if (length == 0) return 0d;

        double dot = 0, magA = 0, magB = 0;
        for (var i = 0; i < length; i++)
        {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }

        if (magA == 0 || magB == 0) return 0d;
        return dot / (Math.Sqrt(magA) * Math.Sqrt(magB));
    }
}
