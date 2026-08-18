namespace CartGenie.Application.Common.Interfaces;

/// <summary>
/// Converts text into a numeric embedding vector for semantic similarity search.
/// Two implementations exist in Infrastructure:
///   - OfflineEmbeddingService: deterministic, hash/keyword based, zero external calls.
///   - OpenAiEmbeddingService: calls OpenAI's embeddings API.
/// Selection is controlled by the "Ai:Provider" config value ("Offline" | "OpenAi"),
/// wired up in Infrastructure's DI registration. No other layer needs to know
/// which implementation is active.
/// </summary>
public interface IEmbeddingService
{
    Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default);

    /// <summary>Batch variant, used by the catalog seeding pipeline.</summary>
    Task<IReadOnlyList<float[]>> GenerateEmbeddingsAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default);
}

/// <summary>
/// Generates the actual shopping recommendations (and conversational replies)
/// once relevant products have been retrieved from the vector store.
/// Same dual-implementation pattern as IEmbeddingService.
/// </summary>
public interface ILlmRecommendationService
{
    Task<RecommendationResult> GenerateRecommendationsAsync(
        string userPrompt,
        IReadOnlyList<RetrievedProduct> retrievedProducts,
        IReadOnlyList<ChatTurn> conversationHistory,
        IReadOnlyList<RecommendedItem>? previousRecommendations,
        CancellationToken cancellationToken = default);
}

public record ChatTurn(string Role, string Content);

public record RetrievedProduct(
    int ProductId,
    string Name,
    string Description,
    string Category,
    string Brand,
    decimal Price,
    string Features,
    double SimilarityScore);

public record RecommendedItem(
    int ProductId,
    string Name,
    int Quantity,
    string Reason,
    double ConfidenceScore,
    decimal Price);

public record RecommendationResult(
    string AssistantMessage,
    IReadOnlyList<RecommendedItem> Items);
