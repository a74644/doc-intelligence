using DocIntelligence.Application.Interfaces;

namespace DocIntelligence.Infrastructure.Parsing;

/// <summary>
/// Naive token-aware text chunker using whitespace tokenization.
/// 
/// Why not character splitting?
/// LLM context limits are measured in tokens, not characters. Splitting by character
/// can cut mid-token and skew the embedding. A "token" here approximates ~4 chars on average
/// for English text — good enough for chunking without a full tokenizer dependency.
/// 
/// Production upgrade path: replace with Microsoft.ML.Tokenizers (TiktokenTokenizer)
/// for exact token counts matching OpenAI's tokenizer. Added to TODO in README.
/// 
/// Overlap strategy: each chunk shares <overlapTokens> words with the next chunk.
/// This ensures that context isn't lost at boundaries — e.g. if a sentence spans
/// two chunks, both chunks contain enough of it to be semantically meaningful.
/// </summary>
public class ChunkingService : IChunkingService
{
    public IEnumerable<TextChunk> Chunk(string text, int chunkSize = 500, int overlapTokens = 50)
    {
        if (string.IsNullOrWhiteSpace(text))
            yield break;

        // Approximate tokenization: split on whitespace
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int index = 0;
        int chunkIndex = 0;

        while (index < words.Length)
        {
            var chunkWords = words.Skip(index).Take(chunkSize).ToArray();
            var content = string.Join(' ', chunkWords);

            yield return new TextChunk(chunkIndex, content, chunkWords.Length);

            chunkIndex++;
            // Advance by (chunkSize - overlapTokens) to create overlap with next chunk
            index += Math.Max(1, chunkSize - overlapTokens);
        }
    }
}
