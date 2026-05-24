using DocIntelligence.Application.Interfaces;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DocIntelligence.Infrastructure.VectorStore;

/// <summary>
/// Qdrant implementation of the vector store.
/// Supports filtering by one OR multiple document IDs via Qdrant's Should (OR) filter.
/// </summary>
public class QdrantVectorStoreService : IVectorStoreService
{
    private readonly QdrantClient _client;
    private readonly string _collectionName;
    private readonly uint _vectorSize;
    private readonly ILogger<QdrantVectorStoreService> _logger;

    public QdrantVectorStoreService(IConfiguration config, ILogger<QdrantVectorStoreService> logger)
    {
        var host = config["Qdrant:Host"] ?? "localhost";
        var port = int.Parse(config["Qdrant:Port"] ?? "6334");
        _collectionName = config["Qdrant:CollectionName"] ?? "doc_chunks";
        _vectorSize     = uint.Parse(config["Qdrant:VectorSize"] ?? "384");
        _client  = new QdrantClient(host, port);
        _logger  = logger;
    }

    public async Task EnsureCollectionExistsAsync(CancellationToken ct = default)
    {
        var collections = await _client.ListCollectionsAsync(ct);
        if (!collections.Any(c => c == _collectionName))
        {
            await _client.CreateCollectionAsync(
                _collectionName,
                new VectorParams { Size = _vectorSize, Distance = Distance.Cosine },
                cancellationToken: ct);

            _logger.LogInformation("Created Qdrant collection '{Collection}'", _collectionName);
        }
    }

    public async Task UpsertVectorsAsync(
        IEnumerable<(Guid ChunkId, Guid DocumentId, float[] Vector, string Content)> vectors,
        CancellationToken ct = default)
    {
        var points = vectors.Select(v => new PointStruct
        {
            Id      = new PointId { Uuid = v.ChunkId.ToString() },
            Vectors = v.Vector,
            Payload =
            {
                ["document_id"] = v.DocumentId.ToString(),
                ["content"]     = v.Content
            }
        }).ToList();

        await _client.UpsertAsync(_collectionName, points, cancellationToken: ct);
        _logger.LogDebug("Upserted {Count} vectors to Qdrant", points.Count);
    }

    public async Task<IEnumerable<VectorSearchResult>> SearchAsync(
        float[] queryVector,
        int topK = 5,
        float minScore = 0.7f,
        IReadOnlyList<Guid>? filterDocumentIds = null,
        CancellationToken ct = default)
    {
        Filter? filter = BuildDocumentFilter(filterDocumentIds);

        var results = await _client.SearchAsync(
            _collectionName,
            queryVector,
            limit:          (ulong)topK,
            scoreThreshold: minScore,
            filter:         filter,
            cancellationToken: ct);

        return results.Select(r => new VectorSearchResult(
            Guid.Parse(r.Id.Uuid),
            Guid.Parse(r.Payload["document_id"].StringValue),
            r.Payload["content"].StringValue,
            r.Score));
    }

    public async Task DeleteByDocumentIdAsync(Guid documentId, CancellationToken ct = default)
    {
        await _client.DeleteAsync(
            _collectionName,
            BuildDocumentFilter([documentId])!,
            cancellationToken: ct);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds a Qdrant filter for one or more document IDs.
    /// Single ID  → Must (exact match, cheaper).
    /// Multiple   → Should (OR across all IDs).
    /// Null/empty → null (no filter; searches entire collection).
    /// </summary>
    private static Filter? BuildDocumentFilter(IReadOnlyList<Guid>? ids)
    {
        if (ids is not { Count: > 0 }) return null;

        var conditions = ids.Select(id => new Condition
        {
            Field = new FieldCondition
            {
                Key   = "document_id",
                Match = new Match { Text = id.ToString() }
            }
        }).ToList();

        if (conditions.Count == 1)
        {
            // Single document — use Must (AND) for a tighter, faster filter
            return new Filter { Must = { conditions[0] } };
        }

        // Multiple documents — use Should (OR) so chunks from ANY of the docs qualify
        var filter = new Filter();
        foreach (var c in conditions) filter.Should.Add(c);
        return filter;
    }
}
