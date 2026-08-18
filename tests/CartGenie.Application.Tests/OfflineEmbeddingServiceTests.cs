using CartGenie.Infrastructure.Ai.Offline;
using Xunit;

namespace CartGenie.Application.Tests;

public class OfflineEmbeddingServiceTests
{
    private readonly OfflineEmbeddingService _service = new();

    [Fact]
    public async Task GenerateEmbeddingAsync_IsDeterministic_ForSameInput()
    {
        var first = await _service.GenerateEmbeddingAsync("gaming chair with rgb lighting");
        var second = await _service.GenerateEmbeddingAsync("gaming chair with rgb lighting");

        Assert.Equal(first.Length, second.Length);
        for (var i = 0; i < first.Length; i++)
        {
            Assert.Equal(first[i], second[i], precision: 6);
        }
    }

    [Fact]
    public async Task GenerateEmbeddingAsync_ProducesUnitLengthVector()
    {
        var embedding = await _service.GenerateEmbeddingAsync("conference room table and chairs");
        var magnitude = Math.Sqrt(embedding.Sum(x => (double)x * x));

        // Should be normalized to (approximately) unit length, since the
        // vector store relies on cosine similarity.
        Assert.InRange(magnitude, 0.99, 1.01);
    }

    [Fact]
    public async Task GenerateEmbeddingAsync_SimilarText_HasHigherCosineSimilarity_ThanUnrelatedText()
    {
        var query = await _service.GenerateEmbeddingAsync("setup a gaming room with a powerful PC");
        var relevant = await _service.GenerateEmbeddingAsync("Gaming PC RTX 4070 high performance desktop for demanding games");
        var unrelated = await _service.GenerateEmbeddingAsync("Mini Fridge Office compact break room appliance");

        var simRelevant = CosineSimilarity(query, relevant);
        var simUnrelated = CosineSimilarity(query, unrelated);

        Assert.True(simRelevant > simUnrelated,
            $"Expected gaming query to be more similar to a gaming PC ({simRelevant}) than a mini fridge ({simUnrelated}).");
    }

    [Fact]
    public async Task GenerateEmbeddingAsync_EmptyString_ReturnsZeroVectorWithoutThrowing()
    {
        var embedding = await _service.GenerateEmbeddingAsync("");
        Assert.NotNull(embedding);
        Assert.All(embedding, v => Assert.Equal(0, v));
    }

    private static double CosineSimilarity(float[] a, float[] b)
    {
        double dot = 0, magA = 0, magB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }
        return dot / (Math.Sqrt(magA) * Math.Sqrt(magB));
    }
}
