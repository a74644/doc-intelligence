using DocIntelligence.Application.DTOs;
using DocIntelligence.Application.Interfaces;
using MediatR;

namespace DocIntelligence.Application.Queries;

public record GetDocumentsQuery(int Page = 1, int PageSize = 20) : IRequest<DocumentListDto>;

public class GetDocumentsQueryHandler : IRequestHandler<GetDocumentsQuery, DocumentListDto>
{
    private readonly IDocumentRepository _documents;

    public GetDocumentsQueryHandler(IDocumentRepository documents) => _documents = documents;

    public async Task<DocumentListDto> Handle(GetDocumentsQuery request, CancellationToken ct)
    {
        var docs = await _documents.GetAllAsync(request.Page, request.PageSize, ct);
        var total = await _documents.CountAsync(ct);

        var dtos = docs.Select(d => new DocumentDto(
            d.Id, d.FileName, d.ContentType, d.FileSizeBytes,
            d.Status, d.TotalChunks, d.CreatedAt, d.IndexedAt, d.ErrorMessage));

        return new DocumentListDto(dtos, total, request.Page, request.PageSize);
    }
}
