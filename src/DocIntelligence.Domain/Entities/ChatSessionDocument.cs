namespace DocIntelligence.Domain.Entities;

/// <summary>
/// Join entity linking a <see cref="ChatSession"/> to one or more <see cref="Document"/>s.
/// A session can span multiple documents so users can ask cross-document questions.
/// </summary>
public class ChatSessionDocument
{
    public Guid ChatSessionId { get; private set; }
    public Guid DocumentId    { get; private set; }

    // Navigation properties — populated by EF Include
    public ChatSession Session  { get; private set; } = null!;
    public Document    Document { get; private set; } = null!;

    private ChatSessionDocument() { }

    public static ChatSessionDocument Create(Guid sessionId, Guid documentId) => new()
    {
        ChatSessionId = sessionId,
        DocumentId    = documentId
    };
}
