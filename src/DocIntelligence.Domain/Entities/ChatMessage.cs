namespace DocIntelligence.Domain.Entities;

public class ChatMessage
{
    public Guid Id { get; private set; }
    public Guid SessionId { get; private set; }
    public string Role { get; private set; } = string.Empty;  // "user" | "assistant"
    public string Content { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    public ChatSession Session { get; private set; } = null!;

    private ChatMessage() { }

    public static ChatMessage Create(Guid sessionId, string role, string content)
    {
        return new ChatMessage
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            Role = role,
            Content = content,
            CreatedAt = DateTime.UtcNow
        };
    }
}
