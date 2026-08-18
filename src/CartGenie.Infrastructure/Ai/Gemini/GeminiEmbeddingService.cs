using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using CartGenie.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CartGenie.Infrastructure.Ai.Gemini;

/// <summary>
/// Generates text embeddings via Google Gemini's text-embedding-004 model.
///
/// API shape used:
///   Single:  POST /v1beta/models/text-embedding-004:embedContent?key={apiKey}
///   Batch:   POST /v1beta/models/text-embedding-004:batchEmbedContents?key={apiKey}
///
/// The batch endpoint is used for the product seeding pipeline (64 products at
/// startup) so we don't fire 64 sequential single requests. Gemini's free tier
/// allows up to 1500 embedding requests per day — seeding uses one batch call.
///
/// Response shape (single):
///   { "embedding": { "values": [0.123, -0.456, ...] } }
///
/// Response shape (batch):
///   { "embeddings": [ { "values": [...] }, { "values": [...] } ] }
/// </summary>
public class GeminiEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _options;
    private readonly ILogger<GeminiEmbeddingService> _logger;

    // Gemini's free tier batchEmbedContents is limited to 100 texts per call.
    private const int MaxBatchSize = 100;

    public GeminiEmbeddingService(
        HttpClient httpClient,
        IOptions<GeminiOptions> options,
        ILogger<GeminiEmbeddingService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        var results = await GenerateEmbeddingsAsync(new[] { text }, cancellationToken);
        return results.Count > 0 ? results[0] : Array.Empty<float>();
    }

    public async Task<IReadOnlyList<float[]>> GenerateEmbeddingsAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
    {
        if (texts.Count == 0) return Array.Empty<float[]>();

        // Split into batches if the list exceeds the per-call limit.
        var allResults = new List<float[]>(texts.Count);
        var batches = texts
            .Select((text, i) => (text, i))
            .GroupBy(t => t.i / MaxBatchSize)
            .Select(g => g.Select(t => t.text).ToList())
            .ToList();

        foreach (var batch in batches)
        {
            var batchResults = batch.Count == 1
                ? new List<float[]> { await EmbedSingleAsync(batch[0], cancellationToken) }
                : await EmbedBatchAsync(batch, cancellationToken);

            allResults.AddRange(batchResults);
        }

        return allResults;
    }

    private async Task<float[]> EmbedSingleAsync(string text, CancellationToken cancellationToken)
    {
        var url = $"{_options.BaseUrl}/models/{_options.EmbeddingModel}:embedContent?key={_options.ApiKey}";

        var body = JsonSerializer.Serialize(new
        {
            content = new
            {
                parts = new[] { new { text } }
            }
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            await EnsureSuccessAsync(response, "embedContent", cancellationToken);

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);

            return ParseValues(doc.RootElement.GetProperty("embedding").GetProperty("values"));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Gemini embedContent call failed. Check Ai:Gemini:ApiKey.");
            throw;
        }
    }

    private async Task<List<float[]>> EmbedBatchAsync(List<string> texts, CancellationToken cancellationToken)
    {
        var url = $"{_options.BaseUrl}/models/{_options.EmbeddingModel}:batchEmbedContents?key={_options.ApiKey}";

        var requests = texts.Select(t => new
        {
            model = $"models/{_options.EmbeddingModel}",
            content = new { parts = new[] { new { text = t } } }
        }).ToArray();

        var body = JsonSerializer.Serialize(new { requests });

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            await EnsureSuccessAsync(response, "batchEmbedContents", cancellationToken);

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);

            var embeddings = doc.RootElement.GetProperty("embeddings");
            return embeddings.EnumerateArray()
                .Select(e => ParseValues(e.GetProperty("values")))
                .ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Gemini batchEmbedContents call failed. Check Ai:Gemini:ApiKey.");
            throw;
        }
    }

    private static float[] ParseValues(JsonElement valuesArray)
    {
        var values = new List<float>();
        foreach (var v in valuesArray.EnumerateArray())
            values.Add(v.GetSingle());
        return values.ToArray();
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response, string endpoint, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"Gemini {endpoint} returned {(int)response.StatusCode}: {body}");
        }
    }
}
