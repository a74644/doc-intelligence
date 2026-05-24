using DocIntelligence.Application.DTOs;
using DocIntelligence.Application.Interfaces;
using DocIntelligence.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DocIntelligence.Application.Commands;

/// <summary>
/// Handles the full document ingestion pipeline:
/// parse → chunk → embed → upsert to Qdrant → persist metadata to SQL Server
/// </summary>
public record UploadDocumentCommand(
    string FileName,
    string ContentType,
    byte[] FileBytes) : IRequest<DocumentDto>;

public class UploadDocumentCommandHandler : IRequestHandler<UploadDocumentCommand, DocumentDto>
{
    private readonly IDocumentRepository _documents;
    private readonly IDocumentParserService _parser;
    private readonly IChunkingService _chunker;
    private readonly IEmbeddingService _embedding;
    private readonly IVectorStoreService _vectorStore;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<UploadDocumentCommandHandler> _logger;

    public UploadDocumentCommandHandler(
        IDocumentRepository documents,
        IDocumentParserService parser,
        IChunkingService chunker,
        IEmbeddingService embedding,
        IVectorStoreService vectorStore,
        IUnitOfWork uow,
        ILogger<UploadDocumentCommandHandler> logger)
    {
        _documents = documents;
        _parser = parser;
        _chunker = chunker;
        _embedding = embedding;
        _vectorStore = vectorStore;
        _uow = uow;
        _logger = logger;
    }

    public async Task<DocumentDto> Handle(UploadDocumentCommand request, CancellationToken ct)
    {
        if (!_parser.CanParse(request.ContentType))
            throw new InvalidOperationException($"Unsupported content type: {request.ContentType}");

        var document = Document.Create(request.FileName, request.ContentType, request.FileBytes.Length);
        await _documents.AddAsync(document, ct);
        await _uow.SaveChangesAsync(ct);

        try
        {
            document.MarkProcessing();
            await _uow.SaveChangesAsync(ct);

            _logger.LogInformation("Parsing document {DocumentId} ({FileName})", document.Id, document.FileName);
            var rawText = await _parser.ExtractTextAsync(request.FileBytes, request.ContentType, ct);

            var textChunks = _chunker.Chunk(rawText).ToList();
            _logger.LogInformation("Document {DocumentId} split into {Count} chunks", document.Id, textChunks.Count);

            // Batch embed — single API call per batch is cheaper than per-chunk calls
            var embeddings = (await _embedding.GenerateEmbeddingsBatchAsync(
                textChunks.Select(c => c.Content), ct)).ToList();

            var domainChunks = textChunks.Select((c, i) =>
                DocumentChunk.Create(document.Id, c.Index, c.Content, c.TokenCount)).ToList();

            await _documents.AddChunksAsync(domainChunks, ct);

            var vectorPayloads = domainChunks.Select((chunk, i) =>
                (chunk.Id, document.Id, embeddings[i], chunk.Content));

            await _vectorStore.UpsertVectorsAsync(vectorPayloads, ct);

            document.MarkIndexed(domainChunks.Count);
            await _uow.SaveChangesAsync(ct);

            _logger.LogInformation("Document {DocumentId} indexed successfully", document.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to index document {DocumentId}", document.Id);
            document.MarkFailed(ex.Message);
            await _uow.SaveChangesAsync(ct);
        }

        return MapToDto(document);
    }

    private static DocumentDto MapToDto(Document d) => new(
        d.Id, d.FileName, d.ContentType, d.FileSizeBytes,
        d.Status, d.TotalChunks, d.CreatedAt, d.IndexedAt, d.ErrorMessage);
}
