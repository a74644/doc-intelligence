using DocIntelligence.Application.DTOs;
using DocIntelligence.Application.Interfaces;
using MediatR;

namespace DocIntelligence.Application.Queries;

public record SearchDocumentQuery(
    string Query,
    Guid? DocumentId = null,
    int TopK = 5,
    float MinScore = 0.70f) : IRequest<IEnumerable<SearchResultDto>>;

public class SearchDocumentQueryHandler : IRequestHandler<SearchDocumentQuery, IEnumerable<SearchResultDto>>
{
    private readonly IEmbeddingService _embedding;
    private readonly IVectorStoreService _vectorStore;
    private readonly IDocumentRepository _documents;

    public SearchDocumentQueryHandler(
        IEmbeddingService embedding,
        IVectorStoreService vectorStore,
        IDocumentRepository documents)
    {
        _embedding = embedding;
        _vectorStore = vectorStore;
        _documents = documents;
    }

    public async Task<IEnumerable<SearchResultDto>> Handle(SearchDocumentQuery request, CancellationToken ct)
    {
        var queryVector = await _embedding.GenerateEmbeddingAsync(request.Query, ct);

        // Wrap the optional single filter into the list form the interface expects
        var filterIds = request.DocumentId.HasValue
            ? (IReadOnlyList<Guid>)[request.DocumentId.Value]
            : null;

        var results = await _vectorStore.SearchAsync(
            queryVector, request.TopK, request.MinScore, filterIds, ct);

        // Enrich with document names — batch fetch to avoid N+1
        var documentIds = results.Select(r => r.DocumentId).Distinct();
        var documentNames = new Dictionary<Guid, string>();
        foreach (var docId in documentIds)
        {
            var doc = await _documents.GetByIdAsync(docId, ct);
            if (doc is not null) documentNames[docId] = doc.FileName;
        }

        return results.Select(r => new SearchResultDto(
            r.ChunkId,
            r.DocumentId,
            documentNames.GetValueOrDefault(r.DocumentId, "Unknown"),
            r.Content,
            r.Score));
    }
}
