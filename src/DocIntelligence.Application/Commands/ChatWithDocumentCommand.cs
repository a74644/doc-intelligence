using DocIntelligence.Application.DTOs;
using DocIntelligence.Application.Interfaces;
using DocIntelligence.Domain.Entities;
using DocIntelligence.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DocIntelligence.Application.Commands;

/// <summary>
/// Ask a question across one or more indexed documents.
/// Pass <see cref="ExistingSessionId"/> to continue an existing conversation;
/// omit it to start a new session.
/// </summary>
public record ChatWithDocumentCommand(
    IReadOnlyList<Guid> DocumentIds,
    Guid? ExistingSessionId,
    string Question) : IRequest<ChatSessionDto>;

public class ChatWithDocumentCommandHandler : IRequestHandler<ChatWithDocumentCommand, ChatSessionDto>
{
    private readonly IDocumentRepository _documents;
    private readonly IChatSessionRepository _sessions;
    private readonly IRagService _rag;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<ChatWithDocumentCommandHandler> _logger;

    public ChatWithDocumentCommandHandler(
        IDocumentRepository documents,
        IChatSessionRepository sessions,
        IRagService rag,
        IUnitOfWork uow,
        ILogger<ChatWithDocumentCommandHandler> logger)
    {
        _documents = documents;
        _sessions  = sessions;
        _rag       = rag;
        _uow       = uow;
        _logger    = logger;
    }

    public async Task<ChatSessionDto> Handle(ChatWithDocumentCommand request, CancellationToken ct)
    {
        // ── Resolve or create the session ─────────────────────────────────────
        // DocumentIds validation only applies to NEW sessions.
        // Continuing sessions (ExistingSessionId set) pass DocumentIds = [] — the
        // session already owns its documents; we load them from the DB below.
        ChatSession session;
        if (request.ExistingSessionId.HasValue)
        {
            session = await _sessions.GetByIdAsync(request.ExistingSessionId.Value, ct)
                ?? throw new KeyNotFoundException($"Session {request.ExistingSessionId} not found.");
        }
        else
        {
            // ── Validate all documents are indexed (new session only) ──────────
            if (request.DocumentIds is not { Count: > 0 })
                throw new ArgumentException("At least one document ID is required.");

            foreach (var docId in request.DocumentIds)
            {
                var doc = await _documents.GetByIdAsync(docId, ct)
                    ?? throw new KeyNotFoundException($"Document {docId} not found.");

                if (doc.Status != DocumentStatus.Indexed)
                    throw new InvalidOperationException(
                        $"Document '{doc.FileName}' is not indexed yet (status: {doc.Status}).");
            }

            session = ChatSession.Create(request.DocumentIds);
            session.SetAutoTitle(request.Question);
            await _sessions.AddAsync(session, ct);
            await _uow.SaveChangesAsync(ct); // persist session + join rows before adding messages
        }

        // ── Build conversation history ─────────────────────────────────────────
        var history = session.Messages
            .OrderBy(m => m.CreatedAt)
            .Select(m => (m.Role, m.Content))
            .Append(("user", request.Question));

        // ── RAG across all attached documents ─────────────────────────────────
        var documentIds = request.ExistingSessionId.HasValue
            ? session.DocumentIds          // continuing session — use its documents
            : request.DocumentIds;

        var ragResponse = await _rag.AskAsync(documentIds, request.Question, history, ct);

        // ── Persist messages (bypass navigation collection to avoid EF quirks) ─
        var userMsg      = ChatMessage.Create(session.Id, "user",      request.Question);
        var assistantMsg = ChatMessage.Create(session.Id, "assistant", ragResponse.Answer);
        await _sessions.AddMessagesAsync([userMsg, assistantMsg], ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Chat session {SessionId} ({DocCount} docs) — {Tokens} prompt tokens",
            session.Id, documentIds.Count, ragResponse.PromptTokensUsed);

        return new ChatSessionDto(
            session.Id,
            session.DocumentIds,
            session.Title,
            session.Messages
                .OrderBy(m => m.CreatedAt)
                .Select(m => new ChatMessageDto(m.Role, m.Content, m.CreatedAt)));
    }
}
