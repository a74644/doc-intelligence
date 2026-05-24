namespace DocIntelligence.Domain.Entities;

/// <summary>
/// Represents a text segment of a document stored in SQL Server for metadata.
/// The actual embedding vector lives in Qdrant, keyed by this chunk's Id.
/// </summary>
public class DocumentChunk
{
    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public int ChunkIndex { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public int TokenCount { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Document Document { get; private set; } = null!;

    private DocumentChunk() { }

    public static DocumentChunk Create(Guid documentId, int chunkIndex, string content, int tokenCount)
    {
        return new DocumentChunk
        {
            Id = Guid.NewGuid(),
            DocumentId = documentId,
            ChunkIndex = chunkIndex,
            Content = content,
            TokenCount = tokenCount,
            CreatedAt = DateTime.UtcNow
        };
    }
}
