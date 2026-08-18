namespace CartGenie.Infrastructure.Ai.OpenAi;

public class OpenAiOptions
{
    public const string SectionName = "Ai:OpenAi";

    public string ApiKey { get; set; } = string.Empty;
    public string EmbeddingModel { get; set; } = "text-embedding-3-small";
    public string ChatModel { get; set; } = "gpt-4.1";
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
}
