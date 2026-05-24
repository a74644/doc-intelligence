using DocIntelligence.Application.DTOs;
using DocIntelligence.Application.Interfaces;
using MediatR;

namespace DocIntelligence.Application.Queries;

/// <summary>
/// Returns all chat sessions, optionally filtered to those that include a specific document.
/// </summary>
public record GetChatHistoryQuery(Guid? DocumentId = null) : IRequest<IEnumerable<ChatHistoryItemDto>>;

public class GetChatHistoryQueryHandler : IRequestHandler<GetChatHistoryQuery, IEnumerable<ChatHistoryItemDto>>
{
    private readonly IChatSessionRepository _sessions;

    public GetChatHistoryQueryHandler(IChatSessionRepository sessions) => _sessions = sessions;

    public async Task<IEnumerable<ChatHistoryItemDto>> Handle(
        GetChatHistoryQuery request, CancellationToken ct)
    {
        var sessions = await _sessions.GetAllWithDetailsAsync(request.DocumentId, ct);

        return sessions.Select(s =>
        {
            var lastMsgAt = s.Messages.Count > 0
                ? s.Messages.Max(m => m.CreatedAt)
                : (DateTime?)null;

            // SessionDocuments is already loaded with its Document nav by GetAllWithDetailsAsync
            var docNames = s.SessionDocuments
                .Select(sd => sd.Document?.FileName ?? "Unknown")
                .ToList()
                .AsReadOnly();

            return new ChatHistoryItemDto(
                SessionId:     s.Id,
                DocumentIds:   s.DocumentIds,
                DocumentNames: docNames,
                Title:         s.Title,
                CreatedAt:     s.CreatedAt,
                MessageCount:  s.Messages.Count,
                LastMessageAt: lastMsgAt);
        });
    }
}
