using DocIntelligence.Application.Interfaces;
using Microsoft.SemanticKernel.Embeddings;
using Microsoft.Extensions.Logging;

namespace DocIntelligence.Infrastructure.AI;

/// <summary>
/// Wraps Semantic Kernel's ITextEmbeddingGenerationService.
/// Using text-embedding-3-small (1536 dims) — good balance of quality vs. cost.
/// Trade-off: text-embedding-3-large is better but ~5x more expensive per token.
/// Swap the model in appsettings without touching this class.
/// </summary>
public class EmbeddingService : IEmbeddingService
{
    private readonly ITextEmbeddingGenerationService _embeddingService;
    private readonly ILogger<EmbeddingService> _logger;

    public EmbeddingService(
        ITextEmbeddingGenerationService embeddingService,
        ILogger<EmbeddingService> logger)
    {
        _embeddingService = embeddingService;
        _logger = logger;
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default)
    {
        var result = await _embeddingService.GenerateEmbeddingsAsync(new[] { text }, cancellationToken: ct);
        return result[0].ToArray();
    }

    public async Task<IEnumerable<float[]>> GenerateEmbeddingsBatchAsync(
        IEnumerable<string> texts, CancellationToken ct = default)
    {
        var textList = texts.ToList();
        _logger.LogDebug("Generating embeddings for {Count} chunks", textList.Count);

        // Batch in groups of 100 to stay within OpenAI rate limits
        const int batchSize = 100;
        var allEmbeddings = new List<float[]>();

        for (int i = 0; i < textList.Count; i += batchSize)
        {
            var batch = textList.Skip(i).Take(batchSize).ToList();
            var results = await _embeddingService.GenerateEmbeddingsAsync(batch, cancellationToken: ct);
            allEmbeddings.AddRange(results.Select(r => r.ToArray()));
        }

        return allEmbeddings;
    }
}
