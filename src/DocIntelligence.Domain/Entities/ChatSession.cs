namespace DocIntelligence.Domain.Entities;

public class ChatSession
{
    public Guid      Id        { get; private set; }
    public DateTime  CreatedAt { get; private set; }

    /// <summary>
    /// User-visible title for this session.
    /// Auto-set from the first question when the session is created;
    /// can be overridden by the user via <see cref="Rename"/>.
    /// </summary>
    public string? Title { get; private set; }

    // ── Documents (many-to-many via ChatSessionDocument) ──────────────────────
    private readonly List<ChatSessionDocument> _sessionDocuments = new();
    public IReadOnlyCollection<ChatSessionDocument> SessionDocuments => _sessionDocuments.AsReadOnly();

    /// <summary>Convenience projection — the IDs of all documents attached to this session.</summary>
    public IReadOnlyList<Guid> DocumentIds =>
        _sessionDocuments.Select(sd => sd.DocumentId).ToList().AsReadOnly();

    // ── Messages ──────────────────────────────────────────────────────────────
    private readonly List<ChatMessage> _messages = new();
    public IReadOnlyCollection<ChatMessage> Messages => _messages.AsReadOnly();

    private ChatSession() { }

    /// <summary>Creates a new session scoped to one or more indexed documents.</summary>
    public static ChatSession Create(IReadOnlyList<Guid> documentIds)
    {
        if (documentIds is not { Count: > 0 })
            throw new ArgumentException("At least one document ID is required.", nameof(documentIds));

        var session = new ChatSession
        {
            Id        = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };

        foreach (var docId in documentIds)
            session._sessionDocuments.Add(ChatSessionDocument.Create(session.Id, docId));

        return session;
    }

    /// <summary>Called on new sessions: uses the first question as the title (max 120 chars).</summary>
    public void SetAutoTitle(string firstQuestion)
    {
        if (Title is not null) return; // don't overwrite an existing title
        Title = firstQuestion.Length > 120
            ? firstQuestion[..117] + "…"
            : firstQuestion;
    }

    /// <summary>User-triggered rename. Trims and enforces 200-char limit.</summary>
    public void Rename(string newTitle)
    {
        var trimmed = newTitle.Trim();
        if (string.IsNullOrEmpty(trimmed))
            throw new ArgumentException("Title cannot be empty.", nameof(newTitle));

        Title = trimmed.Length > 200 ? trimmed[..200] : trimmed;
    }

    public void AddMessage(string role, string content)
    {
        _messages.Add(ChatMessage.Create(Id, role, content));
    }
}
