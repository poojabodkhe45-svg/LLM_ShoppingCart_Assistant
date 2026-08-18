using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using CartGenie.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CartGenie.Infrastructure.Ai.OpenAi;

/// <summary>
/// Real embedding generation via OpenAI's /v1/embeddings endpoint. Activated
/// when configuration "Ai:Provider" = "OpenAi" and "Ai:OpenAi:ApiKey" is set.
/// Mirrors IEmbeddingService exactly so AiAssistantService doesn't need any
/// branching logic to use this instead of OfflineEmbeddingService.
/// </summary>
public class OpenAiEmbeddingService : IEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly OpenAiOptions _options;
    private readonly ILogger<OpenAiEmbeddingService> _logger;

    public OpenAiEmbeddingService(HttpClient httpClient, IOptions<OpenAiOptions> options, ILogger<OpenAiEmbeddingService> logger)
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

    public async Task<IReadOnlyList<float[]>> GenerateEmbeddingsAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        if (texts.Count == 0) return Array.Empty<float[]>();

        var requestBody = JsonSerializer.Serialize(new
        {
            model = _options.EmbeddingModel,
            input = texts
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl}/embeddings")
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

            var data = doc.RootElement.GetProperty("data");
            var results = new List<float[]>(data.GetArrayLength());

            foreach (var item in data.EnumerateArray())
            {
                var embeddingArray = item.GetProperty("embedding");
                var vector = new float[embeddingArray.GetArrayLength()];
                var i = 0;
                foreach (var value in embeddingArray.EnumerateArray())
                {
                    vector[i++] = value.GetSingle();
                }
                results.Add(vector);
            }

            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OpenAI embedding request failed. Check Ai:OpenAi:ApiKey configuration.");
            throw;
        }
    }
}
