using DocIntelligence.Application.Interfaces;
using DocIntelligence.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocIntelligence.Infrastructure.Persistence;

public class ChatSessionRepository : IChatSessionRepository
{
    private readonly AppDbContext _context;
    public ChatSessionRepository(AppDbContext context) => _context = context;

    public Task<ChatSession?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _context.ChatSessions
            .Include(s => s.Messages)
            .Include(s => s.SessionDocuments)
                .ThenInclude(sd => sd.Document)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IEnumerable<ChatSession>> GetAllWithDetailsAsync(
        Guid? documentId, CancellationToken ct = default)
    {
        var query = _context.ChatSessions
            .Include(s => s.Messages)
            .Include(s => s.SessionDocuments)
                .ThenInclude(sd => sd.Document)
            .AsQueryable();

        // Filter to sessions that include the requested document
        if (documentId.HasValue)
            query = query.Where(s =>
                s.SessionDocuments.Any(sd => sd.DocumentId == documentId.Value));

        var sessions = await query.ToListAsync(ct);

        return sessions.OrderByDescending(s => s.Messages.Count > 0
            ? s.Messages.Max(m => m.CreatedAt)
            : s.CreatedAt);
    }

    public async Task AddAsync(ChatSession session, CancellationToken ct = default) =>
        await _context.ChatSessions.AddAsync(session, ct);

    public async Task AddMessagesAsync(IEnumerable<ChatMessage> messages, CancellationToken ct = default) =>
        await _context.ChatMessages.AddRangeAsync(messages, ct);

    public Task UpdateAsync(ChatSession session, CancellationToken ct = default) =>
        Task.CompletedTask; // EF change tracking handles Title updates automatically

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var session = await _context.ChatSessions.FindAsync([id], ct);
        if (session is not null) _context.ChatSessions.Remove(session);
        // EF cascade: ChatMessages + ChatSessionDocuments deleted automatically
    }
}
