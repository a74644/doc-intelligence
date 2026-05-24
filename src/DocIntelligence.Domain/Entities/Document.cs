using DocIntelligence.Domain.Enums;

namespace DocIntelligence.Domain.Entities;

public class Document
{
    public Guid Id { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long FileSizeBytes { get; private set; }
    public DocumentStatus Status { get; private set; }
    public string? ErrorMessage { get; private set; }
    public int TotalChunks { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? IndexedAt { get; private set; }

    private readonly List<DocumentChunk> _chunks = new();
    public IReadOnlyCollection<DocumentChunk> Chunks => _chunks.AsReadOnly();

    private Document() { } // EF Core

    public static Document Create(string fileName, string contentType, long fileSizeBytes)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("File name cannot be empty.", nameof(fileName));

        return new Document
        {
            Id = Guid.NewGuid(),
            FileName = fileName,
            ContentType = contentType,
            FileSizeBytes = fileSizeBytes,
            Status = DocumentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void MarkProcessing() => Status = DocumentStatus.Processing;

    public void MarkIndexed(int totalChunks)
    {
        Status = DocumentStatus.Indexed;
        TotalChunks = totalChunks;
        IndexedAt = DateTime.UtcNow;
    }

    public void MarkFailed(string errorMessage)
    {
        Status = DocumentStatus.Failed;
        ErrorMessage = errorMessage;
    }
}
