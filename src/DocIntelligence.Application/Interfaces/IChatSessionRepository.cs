using DocIntelligence.Domain.Entities;

namespace DocIntelligence.Application.Interfaces;

public interface IChatSessionRepository
{
    /// <summary>Load a session with its messages and attached documents.</summary>
    Task<ChatSession?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Returns all sessions (optionally filtered so at least one attached document
    /// matches <paramref name="documentId"/>) with Messages and SessionDocuments loaded.
    /// Results are ordered by last message time descending (most recent first).
    /// </summary>
    Task<IEnumerable<ChatSession>> GetAllWithDetailsAsync(Guid? documentId, CancellationToken ct = default);

    Task AddAsync(ChatSession session, CancellationToken ct = default);
    Task AddMessagesAsync(IEnumerable<ChatMessage> messages, CancellationToken ct = default);
    Task UpdateAsync(ChatSession session, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
