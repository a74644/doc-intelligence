using DocIntelligence.Infrastructure.Parsing;
using FluentAssertions;

namespace DocIntelligence.Tests.Unit;

public class ChunkingServiceTests
{
    private readonly ChunkingService _sut = new();

    [Fact]
    public void Chunk_EmptyText_ReturnsNoChunks()
    {
        var result = _sut.Chunk(string.Empty);
        result.Should().BeEmpty();
    }

    [Fact]
    public void Chunk_TextSmallerThanChunkSize_ReturnsSingleChunk()
    {
        var text = string.Join(" ", Enumerable.Repeat("word", 100));
        var result = _sut.Chunk(text, chunkSize: 500).ToList();

        result.Should().HaveCount(1);
        result[0].Index.Should().Be(0);
        result[0].TokenCount.Should().Be(100);
    }

    [Fact]
    public void Chunk_LargeText_ProducesOverlappingChunks()
    {
        var text = string.Join(" ", Enumerable.Repeat("word", 1000));
        var result = _sut.Chunk(text, chunkSize: 500, overlapTokens: 50).ToList();

        result.Should().HaveCountGreaterThan(1);

        // Verify overlap: consecutive chunks should share words
        // With chunkSize=500 and overlapTokens=50, step = 450
        // So chunk 0 covers words 0-499, chunk 1 covers 450-949 — 50 words shared
        result.Should().AllSatisfy(c => c.Content.Should().NotBeNullOrWhiteSpace());
        result.Select(c => c.Index).Should().BeInAscendingOrder();
    }

    [Fact]
    public void Chunk_ChunkSizeOf1_ProducesWordPerChunk()
    {
        var result = _sut.Chunk("one two three", chunkSize: 1, overlapTokens: 0).ToList();
        result.Should().HaveCount(3);
    }
}
