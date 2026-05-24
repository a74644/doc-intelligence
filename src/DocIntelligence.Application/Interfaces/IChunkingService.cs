namespace DocIntelligence.Application.Interfaces;

public record TextChunk(int Index, string Content, int TokenCount);

public interface IChunkingService
{
    /// <summary>
    /// Splits text into overlapping chunks of <paramref name="chunkSize"/> tokens
    /// with <paramref name="overlapTokens"/> token overlap between adjacent chunks.
    /// Overlap ensures context isn't lost at chunk boundaries — a trade-off vs. storage cost.
    /// </summary>
    IEnumerable<TextChunk> Chunk(string text, int chunkSize = 500, int overlapTokens = 50);
}
