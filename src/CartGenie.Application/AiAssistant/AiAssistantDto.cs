namespace CartGenie.Application.AiAssistant;

public record ChatRequest(string SessionId, string Message);

public record RecommendedProductDto(
    int ProductId,
    string Name,
    string ImageUrl,
    decimal Price,
    string Category,
    int Quantity,
    string Reason,
    double ConfidenceScore);

public record ChatResponseDto(
    string SessionId,
    string AssistantMessage,
    List<RecommendedProductDto> Recommendations,
    List<ChatHistoryItemDto> History);

public record ChatHistoryItemDto(string Role, string Content, DateTime CreatedAtUtc);

public record SamplePromptDto(string Category, string Prompt);
