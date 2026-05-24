using DocIntelligence.Application.Interfaces;
using DocIntelligence.Domain.Entities;
using DocIntelligence.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DocIntelligence.Infrastructure.Persistence;

public class DocumentRepository : IDocumentRepository
{
    private readonly AppDbContext _context;
    public DocumentRepository(AppDbContext context) => _context = context;

    public Task<Document?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _context.Documents.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IEnumerable<Document>> GetAllAsync(int page, int pageSize, CancellationToken ct = default) =>
        await _context.Documents
            .OrderByDescending(d => d.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _context.Documents.CountAsync(ct);

    public async Task AddAsync(Document document, CancellationToken ct = default) =>
        await _context.Documents.AddAsync(document, ct);

    public Task UpdateAsync(Document document, CancellationToken ct = default)
    {
        _context.Documents.Update(document);
        return Task.CompletedTask;
    }

    public async Task<IEnumerable<DocumentChunk>> GetChunksByDocumentIdAsync(
        Guid documentId, CancellationToken ct = default) =>
        await _context.DocumentChunks
            .Where(c => c.DocumentId == documentId)
            .OrderBy(c => c.ChunkIndex)
            .ToListAsync(ct);

    public async Task AddChunksAsync(IEnumerable<DocumentChunk> chunks, CancellationToken ct = default) =>
        await _context.DocumentChunks.AddRangeAsync(chunks, ct);

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var doc = await _context.Documents.FindAsync([id], ct);
        if (doc is not null) _context.Documents.Remove(doc);
        // EF cascade: DocumentChunks deleted automatically via FK cascade
    }
}
