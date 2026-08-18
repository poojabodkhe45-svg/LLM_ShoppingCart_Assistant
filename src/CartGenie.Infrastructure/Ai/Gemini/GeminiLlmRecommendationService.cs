using System.Text;
using System.Text.Json;
using CartGenie.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CartGenie.Infrastructure.Ai.Gemini;

/// <summary>
/// Generates shopping recommendations via Google Gemini's generateContent API.
///
/// API shape used:
///   POST /v1beta/models/{chatModel}:generateContent?key={apiKey}
///
/// Key differences from OpenAI:
///   - Messages use "contents": [{ "role": "user"|"model", "parts": [{"text": "..."}] }]
///     (Gemini uses "model" instead of "assistant" for the AI turn role)
///   - System instruction is a separate top-level "systemInstruction" field,
///     not a message in the conversation history
///   - JSON mode is enabled via generationConfig.responseMimeType = "application/json"
///     (same structured-output principle as OpenAI's response_format, different shape)
///   - The response lives at candidates[0].content.parts[0].text
///
/// The recommendation output contract is identical to OpenAiLlmRecommendationService —
/// both return RecommendationResult, so AiAssistantService doesn't need to know
/// which provider is active.
/// </summary>
public class GeminiLlmRecommendationService : ILlmRecommendationService
{
    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _options;
    private readonly ILogger<GeminiLlmRecommendationService> _logger;

    public GeminiLlmRecommendationService(
        HttpClient httpClient,
        IOptions<GeminiOptions> options,
        ILogger<GeminiLlmRecommendationService> logger)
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
        var url = $"{_options.BaseUrl}/models/{_options.ChatModel}:generateContent?key={_options.ApiKey}";

        var systemInstruction = BuildSystemInstruction(retrievedProducts, previousRecommendations);
        var contents = BuildContents(conversationHistory, userPrompt);

        var requestBody = new
        {
            systemInstruction = new
            {
                parts = new[] { new { text = systemInstruction } }
            },
            contents,
            generationConfig = new
            {
                responseMimeType = "application/json",
                temperature = 0.4,
                maxOutputTokens = 2048
            }
        };

        var body = JsonSerializer.Serialize(requestBody);

        using var request = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post, url)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new System.Net.Http.HttpRequestException(
                    $"Gemini generateContent returned {(int)response.StatusCode}: {errorBody}");
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            return ParseResponse(json, retrievedProducts);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Gemini generateContent call failed. Check Ai:Gemini:ApiKey and Ai:Gemini:ChatModel.");
            throw;
        }
    }

    /// <summary>
    /// System instruction tells Gemini its role, gives it the candidate product
    /// list to choose from, and — on follow-up turns — the current recommendation
    /// set so it can apply changes like "replace the TV with a projector" in place.
    /// This is sent as a top-level field rather than a conversation turn, which
    /// Gemini handles more reliably than putting it in the first "user" message.
    /// </summary>
    private static string BuildSystemInstruction(
        IReadOnlyList<RetrievedProduct> retrieved,
        IReadOnlyList<RecommendedItem>? previous)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are Cart Genie, an AI shopping assistant. Help shoppers build a complete, sensible product bundle for their stated goal.");
        sb.AppendLine();
        sb.AppendLine("IMPORTANT RULES:");
        sb.AppendLine("- You must STRICTLY restrict your conversation and assistance to the Ecommerce domain: products, store catalog, inventory, adding to cart, product descriptions, setting up rooms/spaces, or shopping recommendations. This includes apparel, drinkware, and stationery products.");
        sb.AppendLine("- If the shopper asks any irrelevant question or makes any prompt other than the Ecommerce domain (such as general knowledge, history, geography, programming/coding, jokes, mathematics, writing essays/stories, philosophy, etc.), you MUST decline to help in a polite but slightly sarcastic, witty, and clever way. Under this condition, return an empty 'items' array in your JSON output.");
        sb.AppendLine("- You may ONLY recommend products from the candidate list below (use their exact productId integer).");
        sb.AppendLine("- Do NOT invent or hallucinate product IDs that are not in the list.");
        sb.AppendLine("- Keep the recommendation list focused — typically 4 to 10 items.");
        sb.AppendLine("- For follow-up requests (e.g. 'replace the TV with a projector', 'add 2 more chairs'), modify the existing list in place rather than rebuilding from scratch.");
        sb.AppendLine();
        sb.AppendLine("CANDIDATE PRODUCTS (retrieved via semantic search for this request):");
        foreach (var p in retrieved)
        {
            sb.AppendLine($"  productId={p.ProductId} | name=\"{p.Name}\" | category={p.Category} | brand={p.Brand} | price=${p.Price:F2} | features=\"{p.Features}\"");
            sb.AppendLine($"    description: {p.Description}");
        }

        if (previous is { Count: > 0 })
        {
            sb.AppendLine();
            sb.AppendLine("CURRENT RECOMMENDATION LIST (modify this for follow-up requests, preserve untouched items):");
            foreach (var item in previous)
            {
                sb.AppendLine($"  productId={item.ProductId} | name=\"{item.Name}\" | qty={item.Quantity} | reason=\"{item.Reason}\"");
            }
        }

        sb.AppendLine();
        sb.AppendLine("REQUIRED RESPONSE FORMAT — respond with ONLY a valid JSON object, no markdown, no extra text:");
        sb.AppendLine("""
{
  "assistantMessage": "A friendly 1-3 sentence reply to the shopper explaining the recommendation.",
  "items": [
    {
      "productId": 1,
      "quantity": 1,
      "reason": "Short explanation of why this product fits the shopper's goal.",
      "confidenceScore": 0.85
    }
  ]
}
""");
        sb.AppendLine("confidenceScore must be a number between 0.0 and 1.0.");

        return sb.ToString();
    }

    /// <summary>
    /// Builds the Gemini "contents" array from conversation history + the current prompt.
    /// Gemini uses "model" as the role name for AI turns (vs "assistant" in OpenAI).
    /// </summary>
    private static object[] BuildContents(IReadOnlyList<ChatTurn> history, string currentPrompt)
    {
        var contents = new List<object>();

        // Cap history to the last 8 turns (4 pairs) to keep context bounded.
        foreach (var turn in history.TakeLast(8))
        {
            var geminiRole = turn.Role == "assistant" ? "model" : "user";
            contents.Add(new
            {
                role = geminiRole,
                parts = new[] { new { text = turn.Content } }
            });
        }

        // Current user prompt (always appended last).
        contents.Add(new
        {
            role = "user",
            parts = new[] { new { text = currentPrompt } }
        });

        return contents.ToArray();
    }

    private RecommendationResult ParseResponse(string responseJson, IReadOnlyList<RetrievedProduct> retrieved)
    {
        var priceLookup = retrieved.ToDictionary(p => p.ProductId, p => p.Price);
        var nameLookup = retrieved.ToDictionary(p => p.ProductId, p => p.Name);

        try
        {
            using var doc = JsonDocument.Parse(responseJson);
            var root = doc.RootElement;

            // Extract the text content from candidates[0].content.parts[0].text
            var candidatesEl = root.GetProperty("candidates");
            var rawText = candidatesEl[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString() ?? "{}";

            // The text itself is the JSON object we asked for.
            using var innerDoc = JsonDocument.Parse(rawText);
            var inner = innerDoc.RootElement;

            var assistantMessage = inner.TryGetProperty("assistantMessage", out var msgEl)
                ? msgEl.GetString() ?? "Here are my recommendations."
                : "Here are my recommendations.";

            var items = new List<RecommendedItem>();
            if (inner.TryGetProperty("items", out var itemsEl) && itemsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in itemsEl.EnumerateArray())
                {
                    if (!item.TryGetProperty("productId", out var pidEl)) continue;
                    var productId = pidEl.GetInt32();

                    // Guard against hallucinated IDs — only accept candidates we sent.
                    if (!nameLookup.ContainsKey(productId))
                    {
                        _logger.LogWarning("Gemini returned productId {Id} which is not in the candidate list — skipping.", productId);
                        continue;
                    }

                    var quantity = item.TryGetProperty("quantity", out var qEl) ? Math.Max(1, qEl.GetInt32()) : 1;
                    var reason = item.TryGetProperty("reason", out var rEl) ? rEl.GetString() ?? "" : "";
                    var confidence = item.TryGetProperty("confidenceScore", out var cEl) ? cEl.GetDouble() : 0.75;

                    items.Add(new RecommendedItem(
                        productId,
                        nameLookup[productId],
                        quantity,
                        reason,
                        Math.Clamp(confidence, 0.0, 1.0),
                        priceLookup[productId]));
                }
            }

            return new RecommendationResult(assistantMessage, items);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Gemini response as JSON. Raw: {Raw}", responseJson);
            return new RecommendationResult(
                "I had a bit of trouble formatting that recommendation — could you try rephrasing your request?",
                Array.Empty<RecommendedItem>());
        }
    }
}
