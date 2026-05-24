using DocIntelligence.Application.Interfaces;
using MediatR;

namespace DocIntelligence.Application.Commands;

public record RenameChatSessionCommand(Guid SessionId, string NewTitle) : IRequest;

public class RenameChatSessionCommandHandler : IRequestHandler<RenameChatSessionCommand>
{
    private readonly IChatSessionRepository _sessions;
    private readonly IUnitOfWork _uow;

    public RenameChatSessionCommandHandler(IChatSessionRepository sessions, IUnitOfWork uow)
    {
        _sessions = sessions;
        _uow = uow;
    }

    public async Task Handle(RenameChatSessionCommand request, CancellationToken ct)
    {
        var session = await _sessions.GetByIdAsync(request.SessionId, ct)
            ?? throw new KeyNotFoundException($"Session {request.SessionId} not found.");

        session.Rename(request.NewTitle); // validates + trims; throws ArgumentException if empty

        // EF Core change tracking picks up the mutation on the tracked entity
        await _uow.SaveChangesAsync(ct);
    }
}
