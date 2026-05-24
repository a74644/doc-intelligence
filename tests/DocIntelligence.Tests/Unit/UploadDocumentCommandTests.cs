using DocIntelligence.Application.Commands;
using DocIntelligence.Application.Interfaces;
using DocIntelligence.Domain.Entities;
using DocIntelligence.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace DocIntelligence.Tests.Unit;

public class UploadDocumentCommandTests
{
    private readonly Mock<IDocumentRepository> _documentRepo = new();
    private readonly Mock<IDocumentParserService> _parser = new();
    private readonly Mock<IChunkingService> _chunker = new();
    private readonly Mock<IEmbeddingService> _embedding = new();
    private readonly Mock<IVectorStoreService> _vectorStore = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly UploadDocumentCommandHandler _handler;

    public UploadDocumentCommandTests()
    {
        _handler = new UploadDocumentCommandHandler(
            _documentRepo.Object,
            _parser.Object,
            _chunker.Object,
            _embedding.Object,
            _vectorStore.Object,
            _uow.Object,
            NullLogger<UploadDocumentCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_UnsupportedContentType_ThrowsInvalidOperationException()
    {
        _parser.Setup(p => p.CanParse(It.IsAny<string>())).Returns(false);

        var command = new UploadDocumentCommand("test.xyz", "application/unknown", new byte[10]);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ValidDocument_ReturnsIndexedStatus()
    {
        // Arrange
        const string contentType = "text/plain";
        var fileBytes = System.Text.Encoding.UTF8.GetBytes("Hello world. This is a test document.");
        var fakeEmbedding = new float[] { 0.1f, 0.2f, 0.3f };
        var fakeChunks = new[] { new TextChunk(0, "Hello world. This is a test document.", 7) };

        _parser.Setup(p => p.CanParse(contentType)).Returns(true);
        _parser.Setup(p => p.ExtractTextAsync(fileBytes, contentType, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Hello world. This is a test document.");
        _chunker.Setup(c => c.Chunk(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns(fakeChunks);
        _embedding.Setup(e => e.GenerateEmbeddingsBatchAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { fakeEmbedding });
        _documentRepo.Setup(r => r.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _documentRepo.Setup(r => r.AddChunksAsync(It.IsAny<IEnumerable<DocumentChunk>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _vectorStore.Setup(v => v.UpsertVectorsAsync(It.IsAny<IEnumerable<(Guid, Guid, float[], string)>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(
            new UploadDocumentCommand("test.txt", contentType, fileBytes),
            CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Status.Should().Be(DocumentStatus.Indexed);
        result.TotalChunks.Should().Be(1);
        _vectorStore.Verify(v => v.UpsertVectorsAsync(It.IsAny<IEnumerable<(Guid, Guid, float[], string)>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
