using DocIntelligence.Domain.Enums;

namespace DocIntelligence.Application.DTOs;

public record DocumentDto(
    Guid Id,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    DocumentStatus Status,
    int TotalChunks,
    DateTime CreatedAt,
    DateTime? IndexedAt,
    string? ErrorMessage);

public record DocumentListDto(
    IEnumerable<DocumentDto> Items,
    int TotalCount,
    int Page,
    int PageSize);

public record SearchResultDto(
    Guid ChunkId,
    Guid DocumentId,
    string DocumentName,
    string Content,
    float RelevanceScore);

public record ChatMessageDto(string Role, string Content, DateTime CreatedAt);

public record ChatSessionDto(
    Guid SessionId,
    IReadOnlyList<Guid> DocumentIds,   // ← multi-document: list of all attached doc IDs
    string? Title,
    IEnumerable<ChatMessageDto> Messages);

public record ChatHistoryItemDto(
    Guid SessionId,
    IReadOnlyList<Guid> DocumentIds,
    IReadOnlyList<string> DocumentNames,   // parallel list of file names for display
    string? Title,
    DateTime CreatedAt,
    int MessageCount,
    DateTime? LastMessageAt);
