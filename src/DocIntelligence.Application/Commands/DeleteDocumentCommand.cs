using DocIntelligence.Application.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DocIntelligence.Application.Commands;

public record DeleteDocumentCommand(Guid DocumentId) : IRequest;

public class DeleteDocumentCommandHandler : IRequestHandler<DeleteDocumentCommand>
{
    private readonly IDocumentRepository _documents;
    private readonly IVectorStoreService _vectorStore;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<DeleteDocumentCommandHandler> _logger;

    public DeleteDocumentCommandHandler(
        IDocumentRepository documents,
        IVectorStoreService vectorStore,
        IUnitOfWork uow,
        ILogger<DeleteDocumentCommandHandler> logger)
    {
        _documents   = documents;
        _vectorStore = vectorStore;
        _uow         = uow;
        _logger      = logger;
    }

    public async Task Handle(DeleteDocumentCommand request, CancellationToken ct)
    {
        var doc = await _documents.GetByIdAsync(request.DocumentId, ct)
            ?? throw new KeyNotFoundException($"Document {request.DocumentId} not found.");

        // 1. Remove vectors from Qdrant first (idempotent — safe if already absent)
        await _vectorStore.DeleteByDocumentIdAsync(request.DocumentId, ct);

        // 2. Remove from SQL (cascade deletes DocumentChunks via FK)
        await _documents.DeleteAsync(request.DocumentId, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Deleted document {DocumentId} ({FileName})", doc.Id, doc.FileName);
    }
}
