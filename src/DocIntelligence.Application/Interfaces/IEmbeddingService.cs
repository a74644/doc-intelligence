namespace DocIntelligence.Application.Interfaces;

public interface IEmbeddingService
{
    /// <summary>
    /// Generates a float embedding vector for the given text using OpenAI text-embedding-3-small
    /// via Semantic Kernel's memory abstraction. Model is configurable in appsettings.
    /// </summary>
    Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default);

    Task<IEnumerable<float[]>> GenerateEmbeddingsBatchAsync(
        IEnumerable<string> texts, CancellationToken ct = default);
}
