namespace CartGenie.Domain.Entities;

/// <summary>
/// One AI shopping-assistant conversation, scoped to a session id.
/// Holds the running message history so follow-ups like
/// "replace the TV with a projector" can be resolved against prior context.
/// </summary>
public class ChatSession
{
    public int Id { get; set; }
    public string SessionId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public List<ChatMessage> Messages { get; set; } = new();

    /// <summary>
    /// The most recent set of recommended products for this session, stored
    /// as JSON so the assistant can "remember" what it last recommended and
    /// modify that list in place rather than starting over.
    /// </summary>
    public string? LastRecommendationsJson { get; set; }
}

public enum ChatRole
{
    User = 0,
    Assistant = 1
}

public class ChatMessage
{
    public int Id { get; set; }
    public int ChatSessionId { get; set; }
    public ChatSession? ChatSession { get; set; }

    public ChatRole Role { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
