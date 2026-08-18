using System.Text.Json;
using CartGenie.Application.Common.Interfaces;
using CartGenie.Domain.Entities;

namespace CartGenie.Application.AiAssistant;

public interface IAiAssistantService
{
    Task<ChatResponseDto> ChatAsync(ChatRequest request, CancellationToken cancellationToken = default);
    List<SamplePromptDto> GetSamplePrompts();
}

/// <summary>
/// Orchestrates the full RAG pipeline described in the spec:
///   1. Embed the user's natural-language prompt.
///   2. Search the vector store for semantically similar products.
///   3. Hand the retrieved products + conversation history + previous
///      recommendations to the LLM recommendation service.
///   4. Persist the turn (and the new recommendation set) so follow-ups
///      like "replace the TV with a projector" can be resolved in context.
///
/// This class is provider-agnostic: it depends only on IEmbeddingService
/// and ILlmRecommendationService, so it behaves identically whether the
/// Offline or OpenAI implementations are active.
/// </summary>
public class AiAssistantService : IAiAssistantService
{
    private const int TopK = 12;

    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorStore _vectorStore;
    private readonly ILlmRecommendationService _llmService;
    private readonly IProductRepository _productRepository;
    private readonly IChatSessionRepository _chatSessionRepository;

    public AiAssistantService(
        IEmbeddingService embeddingService,
        IVectorStore vectorStore,
        ILlmRecommendationService llmService,
        IProductRepository productRepository,
        IChatSessionRepository chatSessionRepository)
    {
        _embeddingService = embeddingService;
        _vectorStore = vectorStore;
        _llmService = llmService;
        _productRepository = productRepository;
        _chatSessionRepository = chatSessionRepository;
    }

    public async Task<ChatResponseDto> ChatAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        var session = await _chatSessionRepository.GetOrCreateBySessionIdAsync(request.SessionId, cancellationToken);

        // 1. Embed the prompt.
        var queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(request.Message, cancellationToken);

        // 2. Semantic search against the vector store.
        var hits = await _vectorStore.SearchAsync(queryEmbedding, TopK, cancellationToken);
        var hitScores = hits.ToDictionary(h => h.ProductId, h => h.Score);

        var retrievedProductEntities = await _productRepository.GetByIdsAsync(hits.Select(h => h.ProductId), cancellationToken);
        var retrievedProducts = retrievedProductEntities
            .Select(p => new RetrievedProduct(
                p.Id, p.Name, p.Description, p.Category, p.Brand, p.Price, p.Features,
                hitScores.TryGetValue(p.Id, out var score) ? score : 0d))
            .OrderByDescending(p => p.SimilarityScore)
            .ToList();

        // Conversation history for context (cap to last 10 turns to keep prompts bounded).
        var history = session.Messages
            .OrderBy(m => m.CreatedAtUtc)
            .TakeLast(10)
            .Select(m => new ChatTurn(m.Role == ChatRole.User ? "user" : "assistant", m.Content))
            .ToList();

        var previousRecommendations = string.IsNullOrWhiteSpace(session.LastRecommendationsJson)
            ? null
            : JsonSerializer.Deserialize<List<RecommendedItem>>(session.LastRecommendationsJson);

        // 3. Generate recommendations via the active LLM provider (offline or OpenAI).
        var result = await _llmService.GenerateRecommendationsAsync(
            request.Message, retrievedProducts, history, previousRecommendations, cancellationToken);

        // 4. Persist the turn + new recommendation set.
        session.Messages.Add(new ChatMessage { Role = ChatRole.User, Content = request.Message });
        session.Messages.Add(new ChatMessage { Role = ChatRole.Assistant, Content = result.AssistantMessage });
        session.LastRecommendationsJson = JsonSerializer.Serialize(result.Items);
        session.UpdatedAtUtc = DateTime.UtcNow;
        await _chatSessionRepository.SaveAsync(session, cancellationToken);

        // Hydrate recommendation DTOs with current product display data.
        var recommendedProductIds = result.Items.Select(i => i.ProductId).ToList();
        var recommendedEntities = (await _productRepository.GetByIdsAsync(recommendedProductIds, cancellationToken))
            .ToDictionary(p => p.Id);

        var recommendationDtos = result.Items
            .Where(i => recommendedEntities.ContainsKey(i.ProductId))
            .Select(i =>
            {
                var p = recommendedEntities[i.ProductId];
                return new RecommendedProductDto(p.Id, p.Name, p.ImageUrl, p.Price, p.Category, i.Quantity, i.Reason, i.ConfidenceScore);
            })
            .ToList();

        var historyDtos = session.Messages
            .OrderBy(m => m.CreatedAtUtc)
            .Select(m => new ChatHistoryItemDto(m.Role == ChatRole.User ? "user" : "assistant", m.Content, m.CreatedAtUtc))
            .ToList();

        return new ChatResponseDto(request.SessionId, result.AssistantMessage, recommendationDtos, historyDtos);
    }

    public List<SamplePromptDto> GetSamplePrompts() => new()
    {
        new("Office", "Setup a new office conference room"),
        new("Office", "Build a startup office for 20 employees"),
        new("Office", "Furnish a reception area"),
        new("Gaming", "Build a high-end gaming setup"),
        new("Gaming", "Budget gaming room"),
        new("Gaming", "Streaming setup"),
        new("Home Office", "Setup a work from home office"),
        new("Home Office", "Minimalist office setup"),
        new("Home Office", "Productivity workspace"),
        new("Education", "Setup a computer lab"),
        new("Education", "Classroom presentation setup"),
        new("Events", "Setup a seminar room"),
        new("Events", "Podcast recording studio"),
    };
}
