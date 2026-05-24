using DocIntelligence.Application.DTOs;
using DocIntelligence.Application.Interfaces;
using MediatR;

namespace DocIntelligence.Application.Queries;

/// <summary>Loads a single chat session with all its messages.</summary>
public record GetChatSessionQuery(Guid SessionId) : IRequest<ChatSessionDto>;

public class GetChatSessionQueryHandler : IRequestHandler<GetChatSessionQuery, ChatSessionDto>
{
    private readonly IChatSessionRepository _sessions;

    public GetChatSessionQueryHandler(IChatSessionRepository sessions) => _sessions = sessions;

    public async Task<ChatSessionDto> Handle(GetChatSessionQuery request, CancellationToken ct)
    {
        var session = await _sessions.GetByIdAsync(request.SessionId, ct)
            ?? throw new KeyNotFoundException($"Session {request.SessionId} not found.");

        return new ChatSessionDto(
            SessionId:   session.Id,
            DocumentIds: session.DocumentIds,
            Title:       session.Title,
            Messages:    session.Messages
                             .OrderBy(m => m.CreatedAt)
                             .Select(m => new ChatMessageDto(m.Role, m.Content, m.CreatedAt)));
    }
}
