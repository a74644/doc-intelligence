namespace DocIntelligence.Application.Interfaces;

public record VectorSearchResult(Guid ChunkId, Guid DocumentId, string Content, float Score);

public interface IVectorStoreService
{
    /// <summary>Ensures the Qdrant collection exists; called once on startup.</summary>
    Task EnsureCollectionExistsAsync(CancellationToken ct = default);

    Task UpsertVectorsAsync(
        IEnumerable<(Guid ChunkId, Guid DocumentId, float[] Vector, string Content)> vectors,
        CancellationToken ct = default);

    /// <summary>
    /// Searches for the top-K nearest vectors.
    /// When <paramref name="filterDocumentIds"/> is provided the search is restricted to
    /// those documents only (OR filter — a chunk from any listed document qualifies).
    /// Pass null or an empty list to search the entire collection.
    /// </summary>
    Task<IEnumerable<VectorSearchResult>> SearchAsync(
        float[] queryVector,
        int topK = 5,
        float minScore = 0.7f,
        IReadOnlyList<Guid>? filterDocumentIds = null,
        CancellationToken ct = default);

    Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken ct = default);
}
