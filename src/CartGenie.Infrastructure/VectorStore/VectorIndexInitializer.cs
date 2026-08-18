using CartGenie.Application.Common.Interfaces;
using CartGenie.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CartGenie.Infrastructure.VectorStore;

/// <summary>
/// Ensures every product has an embedding (generating any missing ones via
/// the active IEmbeddingService - offline or OpenAI) and loads the full set
/// into the in-process IVectorStore. Run once at startup.
/// </summary>
public static class VectorIndexInitializer
{
    public static async Task InitializeAsync(
        CartGenieDbContext dbContext,
        IEmbeddingService embeddingService,
        IVectorStore vectorStore,
        ILogger logger)
    {
        var products = await dbContext.Products.Where(p => p.IsActive).ToListAsync();

        var missingEmbedding = products.Where(p => string.IsNullOrWhiteSpace(p.EmbeddingCsv)).ToList();
        if (missingEmbedding.Count > 0)
        {
            logger.LogInformation("Generating embeddings for {Count} products...", missingEmbedding.Count);

            var texts = missingEmbedding
                .Select(p => $"{p.Name}. {p.Description} Category: {p.Category}. Brand: {p.Brand}. Features: {p.Features}")
                .ToList();

            var embeddings = await embeddingService.GenerateEmbeddingsAsync(texts);

            for (var i = 0; i < missingEmbedding.Count; i++)
            {
                missingEmbedding[i].EmbeddingCsv = string.Join(',', embeddings[i].Select(f => f.ToString("G9")));
            }

            await dbContext.SaveChangesAsync();
            logger.LogInformation("Embedding generation complete.");
        }

        var records = products
            .Where(p => !string.IsNullOrWhiteSpace(p.EmbeddingCsv))
            .Select(p => new VectorRecord(p.Id, ParseEmbedding(p.EmbeddingCsv!)))
            .ToList();

        await vectorStore.IndexAsync(records);
        logger.LogInformation("Vector store indexed with {Count} products.", records.Count);
    }

    private static float[] ParseEmbedding(string csv) =>
        csv.Split(',', StringSplitOptions.RemoveEmptyEntries)
           .Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture))
           .ToArray();
}
