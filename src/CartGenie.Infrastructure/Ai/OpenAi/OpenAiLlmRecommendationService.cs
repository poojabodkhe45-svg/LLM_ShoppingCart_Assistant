using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using CartGenie.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CartGenie.Infrastructure.Ai.OpenAi;

/// <summary>
/// Real recommendation generation via OpenAI's chat completions API, using
/// JSON-mode structured output so the response maps directly onto
/// RecommendationResult without brittle text parsing. Activated when
/// configuration "Ai:Provider" = "OpenAi".
/// </summary>
public class OpenAiLlmRecommendationService : ILlmRecommendationService
{
    private readonly HttpClient _httpClient;
    private readonly OpenAiOptions _options;
    private readonly ILogger<OpenAiLlmRecommendationService> _logger;

    public OpenAiLlmRecommendationService(HttpClient httpClient, IOptions<OpenAiOptions> options, ILogger<OpenAiLlmRecommendationService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<RecommendationResult> GenerateRecommendationsAsync(
        string userPrompt,
        IReadOnlyList<RetrievedProduct> retrievedProducts,
        IReadOnlyList<ChatTurn> conversationHistory,
        IReadOnlyList<RecommendedItem>? previousRecommendations,
        CancellationToken cancellationToken = default)
    {
        var systemPrompt = BuildSystemPrompt(retrievedProducts, previousRecommendations);

        var messages = new List<object> { new { role = "system", content = systemPrompt } };
        foreach (var turn in conversationHistory)
        {
            messages.Add(new { role = turn.Role, content = turn.Content });
        }
        messages.Add(new { role = "user", content = userPrompt });

        var requestBody = JsonSerializer.Serialize(new
        {
            model = _options.ChatModel,
            messages,
            response_format = new { type = "json_object" },
            temperature = 0.4
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl}/chat/completions")
        {
            Content = new StringContent(requestBody, Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);

            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? "{}";

            return ParseModelResponse(content, retrievedProducts);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OpenAI chat completion request failed. Check Ai:OpenAi:ApiKey configuration.");
            throw;
        }
    }

    private static string BuildSystemPrompt(IReadOnlyList<RetrievedProduct> retrieved, IReadOnlyList<RecommendedItem>? previous)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are Cart Genie's AI shopping assistant. You help shoppers build a complete, ");
        sb.AppendLine("sensible product bundle for their stated goal (e.g. 'setup a conference room').");
        sb.AppendLine();
        sb.AppendLine("IMPORTANT RULES:");
        sb.AppendLine("- You must STRICTLY restrict your conversation and assistance to the Ecommerce domain: products, store catalog, inventory, adding to cart, product descriptions, setting up rooms/spaces, or shopping recommendations. This includes apparel, drinkware, and stationery products.");
        sb.AppendLine("- If the shopper asks any irrelevant question or makes any prompt other than the Ecommerce domain (such as general knowledge, history, geography, programming/coding, jokes, mathematics, writing essays/stories, philosophy, etc.), you MUST decline to help in a polite but slightly sarcastic, witty, and clever way. Under this condition, return an empty 'items' array in your JSON output.");
        sb.AppendLine("- You may ONLY recommend products from the candidate list below (use their exact productId).");
        sb.AppendLine("Do not invent products or productIds that are not listed.");
        sb.AppendLine();
        sb.AppendLine("Candidate products (retrieved via semantic search for this request):");
        foreach (var p in retrieved)
        {
            sb.AppendLine($"- productId={p.ProductId}, name=\"{p.Name}\", category={p.Category}, brand={p.Brand}, " +
                           $"price={p.Price}, features=\"{p.Features}\", description=\"{p.Description}\"");
        }

        if (previous is { Count: > 0 })
        {
            sb.AppendLine();
            sb.AppendLine("The shopper's current recommendation list (modify this in place for follow-up requests " +
                           "like replacements, quantity changes, or re-tiering — don't discard it unless asked to start over):");
            foreach (var item in previous)
            {
                sb.AppendLine($"- productId={item.ProductId}, name=\"{item.Name}\", quantity={item.Quantity}, reason=\"{item.Reason}\"");
            }
        }

        sb.AppendLine();
        sb.AppendLine("Respond with ONLY a JSON object in this exact shape, no markdown fences, no extra text:");
        sb.AppendLine("""
        {
          "assistantMessage": "a short, friendly 1-3 sentence reply to the shopper",
          "items": [
            { "productId": 0, "quantity": 1, "reason": "why this fits", "confidenceScore": 0.0 }
          ]
        }
        """);
        sb.AppendLine("confidenceScore must be between 0 and 1. Keep the item list focused (typically 3-10 items).");

        return sb.ToString();
    }

    private static RecommendationResult ParseModelResponse(string content, IReadOnlyList<RetrievedProduct> retrieved)
    {
        var priceLookup = retrieved.ToDictionary(p => p.ProductId, p => p.Price);
        var nameLookup = retrieved.ToDictionary(p => p.ProductId, p => p.Name);

        try
        {
            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            var assistantMessage = root.TryGetProperty("assistantMessage", out var msgEl)
                ? msgEl.GetString() ?? "Here are my recommendations."
                : "Here are my recommendations.";

            var items = new List<RecommendedItem>();
            if (root.TryGetProperty("items", out var itemsEl) && itemsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in itemsEl.EnumerateArray())
                {
                    var productId = item.GetProperty("productId").GetInt32();
                    if (!nameLookup.ContainsKey(productId)) continue; // guard against hallucinated ids

                    var quantity = item.TryGetProperty("quantity", out var qEl) ? Math.Max(1, qEl.GetInt32()) : 1;
                    var reason = item.TryGetProperty("reason", out var rEl) ? rEl.GetString() ?? "" : "";
                    var confidence = item.TryGetProperty("confidenceScore", out var cEl) ? cEl.GetDouble() : 0.7;

                    items.Add(new RecommendedItem(productId, nameLookup[productId], quantity, reason, confidence, priceLookup[productId]));
                }
            }

            return new RecommendationResult(assistantMessage, items);
        }
        catch (JsonException)
        {
            return new RecommendationResult(
                "I had trouble structuring a recommendation just now — could you try rephrasing your request?",
                Array.Empty<RecommendedItem>());
        }
    }
}
