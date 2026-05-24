using DocIntelligence.Application.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DocIntelligence.Application.Commands;

public record DeleteChatSessionCommand(Guid SessionId) : IRequest;

public class DeleteChatSessionCommandHandler : IRequestHandler<DeleteChatSessionCommand>
{
    private readonly IChatSessionRepository _sessions;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<DeleteChatSessionCommandHandler> _logger;

    public DeleteChatSessionCommandHandler(
        IChatSessionRepository sessions,
        IUnitOfWork uow,
        ILogger<DeleteChatSessionCommandHandler> logger)
    {
        _sessions = sessions;
        _uow      = uow;
        _logger   = logger;
    }

    public async Task Handle(DeleteChatSessionCommand request, CancellationToken ct)
    {
        // Verify it exists before deleting
        var session = await _sessions.GetByIdAsync(request.SessionId, ct)
            ?? throw new KeyNotFoundException($"Session {request.SessionId} not found.");

        await _sessions.DeleteAsync(request.SessionId, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Deleted chat session {SessionId} ({Title})", session.Id, session.Title);
    }
}
