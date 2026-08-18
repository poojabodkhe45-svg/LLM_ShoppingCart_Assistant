using CartGenie.Application.Common.Interfaces;
using CartGenie.Infrastructure.VectorStore;
using Xunit;

namespace CartGenie.Application.Tests;

public class InMemoryCosineVectorStoreTests
{
    [Fact]
    public async Task SearchAsync_ReturnsTopKResultsOrderedByDescendingSimilarity()
    {
        var store = new InMemoryCosineVectorStore();

        await store.IndexAsync(new[]
        {
            new VectorRecord(1, new float[] { 1, 0, 0 }),
            new VectorRecord(2, new float[] { 0, 1, 0 }),
            new VectorRecord(3, new float[] { 0.9f, 0.1f, 0 }),
        });

        var results = await store.SearchAsync(new float[] { 1, 0, 0 }, topK: 2);

        Assert.Equal(2, results.Count);
        Assert.Equal(1, results[0].ProductId); // exact match should rank first
        Assert.Equal(3, results[1].ProductId); // near match should rank second
        Assert.True(results[0].Score > results[1].Score);
    }

    [Fact]
    public async Task IsIndexed_ReflectsWhetherIndexAsyncHasBeenCalled()
    {
        var store = new InMemoryCosineVectorStore();
        Assert.False(store.IsIndexed);

        await store.IndexAsync(new[] { new VectorRecord(1, new float[] { 1, 0 }) });
        Assert.True(store.IsIndexed);
    }

    [Fact]
    public async Task SearchAsync_OnEmptyIndex_ReturnsEmptyList()
    {
        var store = new InMemoryCosineVectorStore();
        var results = await store.SearchAsync(new float[] { 1, 0 }, topK: 5);
        Assert.Empty(results);
    }
}
