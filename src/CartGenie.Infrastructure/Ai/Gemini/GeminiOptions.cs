namespace CartGenie.Infrastructure.Ai.Gemini;

/// <summary>
/// Configuration for Google Gemini API integration.
/// Bound from the "Ai:Gemini" section in appsettings.
///
/// Free-tier model recommendations:
///   EmbeddingModel : "text-embedding-004"     — 768-dimension embeddings,
///                                               free tier: 1500 req/day
///   ChatModel      : "gemini-2.0-flash"        — fast, generous free quota
///                    "gemini-1.5-flash"         — fallback if 2.0 unavailable
///
/// Get your API key at https://aistudio.google.com/app/apikey (free, no card needed).
/// </summary>
public class GeminiOptions
{
    public const string SectionName = "Ai:Gemini";

    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Embedding model name. gemini-embedding-001 is the recommended free-tier choice.</summary>
    public string EmbeddingModel { get; set; } = "gemini-embedding-001";

    /// <summary>Chat/generation model. gemini-2.0-flash has a very generous free quota.</summary>
    public string ChatModel { get; set; } = "gemini-3.5-flash";

    /// <summary>Gemini REST API base URL. Unlikely to need changing.</summary>
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta";
}
