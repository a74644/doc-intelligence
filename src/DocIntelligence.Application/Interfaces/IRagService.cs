namespace DocIntelligence.Application.Interfaces;

public interface IRagService
{
    /// <summary>
    /// Core RAG pipeline:
    /// 1. Embed the user query
    /// 2. Semantic search in Qdrant across ALL supplied document IDs (OR filter)
    /// 3. Build a grounded prompt with retrieved context
    /// 4. Call the LLM via Semantic Kernel
    /// Returns the assistant reply and the source chunks used.
    /// </summary>
    Task<RagResponse> AskAsync(
        IReadOnlyList<Guid> documentIds,
        string question,
        IEnumerable<(string Role, string Content)> conversationHistory,
        CancellationToken ct = default);
}

public record RagResponse(
    string Answer,
    IEnumerable<string> SourceChunks,
    int PromptTokensUsed);
