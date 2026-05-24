using DocIntelligence.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.Extensions.Logging;

namespace DocIntelligence.Infrastructure.AI;

/// <summary>
/// RAG (Retrieval-Augmented Generation) pipeline.
/// Supports querying across multiple documents simultaneously — chunks from all
/// supplied document IDs compete in the same semantic search, so the most
/// relevant content wins regardless of which document it came from.
/// </summary>
public class RagService : IRagService
{
    private readonly IEmbeddingService _embedding;
    private readonly IVectorStoreService _vectorStore;
    private readonly IChatCompletionService _chatCompletion;
    private readonly ILogger<RagService> _logger;
    private readonly float _minScore;

    private const string SystemPrompt = """
        You are an intelligent document assistant. Answer questions based ONLY on the context
        provided below. The context may come from multiple documents — each source is labelled.
        If the answer is not in the context, say so clearly.
        Do not hallucinate or use knowledge outside the provided context.
        Be concise and cite which source supports your answer.
        """;

    public RagService(
        IEmbeddingService embedding,
        IVectorStoreService vectorStore,
        IChatCompletionService chatCompletion,
        IConfiguration config,
        ILogger<RagService> logger)
    {
        _embedding      = embedding;
        _vectorStore    = vectorStore;
        _chatCompletion = chatCompletion;
        _logger         = logger;
        _minScore = float.Parse(config["Qdrant:MinScore"] ?? "0.30");
    }

    public async Task<RagResponse> AskAsync(
        IReadOnlyList<Guid> documentIds,
        string question,
        IEnumerable<(string Role, string Content)> conversationHistory,
        CancellationToken ct = default)
    {
        // Step 1: Embed the question
        var queryVector = await _embedding.GenerateEmbeddingAsync(question, ct);

        // Step 2: Retrieve top-K semantically similar chunks from Qdrant
        //         The OR filter means chunks from ANY of the supplied documents qualify.
        //         topK is per-search; with N docs we still get the single best-ranked pool.
        var relevantChunks = (await _vectorStore.SearchAsync(
            queryVector, topK: 5, minScore: _minScore,
            filterDocumentIds: documentIds, ct)).ToList();

        if (!relevantChunks.Any())
        {
            return new RagResponse(
                "I couldn't find relevant information in the selected documents to answer your question.",
                [], 0);
        }

        // Step 3: Build grounded context, labelled by document ID so the LLM can cite sources
        var context = string.Join("\n\n---\n\n",
            relevantChunks.Select((c, i) =>
                $"[Source {i + 1} | Document: {c.DocumentId}]\n{c.Content}"));

        // Step 4: Build chat history for multi-turn support
        var chatHistory = new ChatHistory(SystemPrompt);

        var recentHistory = conversationHistory
            .SkipLast(1)   // exclude current question — added below with grounded context
            .TakeLast(6);

        foreach (var (role, content) in recentHistory)
        {
            if (role == "user") chatHistory.AddUserMessage(content);
            else chatHistory.AddAssistantMessage(content);
        }

        // Step 5: Add the grounded question
        chatHistory.AddUserMessage($"""
            Context from documents:
            {context}

            Question: {question}
            """);

        // Step 6: Generate answer
        var response = await _chatCompletion.GetChatMessageContentAsync(
            chatHistory, cancellationToken: ct);

        var answer     = response.Content ?? "Unable to generate a response.";
        var tokensUsed = 0;
        if (response.Metadata?.TryGetValue("Usage", out var usage) == true &&
            usage is OpenAI.Chat.ChatTokenUsage tokenUsage)
        {
            tokensUsed = tokenUsage.TotalTokenCount;
        }

        _logger.LogInformation(
            "RAG query across {DocCount} doc(s) — {ChunkCount} chunks retrieved, " +
            "score range {MinScore:F2}–{MaxScore:F2}",
            documentIds.Count,
            relevantChunks.Count,
            relevantChunks.Min(c => c.Score),
            relevantChunks.Max(c => c.Score));

        return new RagResponse(answer, relevantChunks.Select(c => c.Content), tokensUsed);
    }
}
