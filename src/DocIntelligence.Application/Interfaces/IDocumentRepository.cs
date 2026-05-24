using DocIntelligence.Domain.Entities;
using DocIntelligence.Domain.Enums;

namespace DocIntelligence.Application.Interfaces;

public interface IDocumentRepository
{
    Task<Document?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<Document>> GetAllAsync(int page, int pageSize, CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
    Task AddAsync(Document document, CancellationToken ct = default);
    Task UpdateAsync(Document document, CancellationToken ct = default);
    Task<IEnumerable<DocumentChunk>> GetChunksByDocumentIdAsync(Guid documentId, CancellationToken ct = default);
    Task AddChunksAsync(IEnumerable<DocumentChunk> chunks, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
