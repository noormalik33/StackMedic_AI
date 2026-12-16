using StackMedicAI.Infrastructure.RAG;
using Xunit;

namespace StackMedicAI.Tests.UnitTests.AI;

public class RagRetrievalTests
{
    [Fact]
    public void CosineSimilarityRanksIdenticalVectorHighest()
    {
        Assert.Equal(1d, VectorSearchService.Cosine([1, 0], [1, 0]), 6);
        Assert.True(VectorSearchService.Cosine([1, 0], [1, 0]) > VectorSearchService.Cosine([1, 0], [0, 1]));
    }

    [Theory]
    [InlineData(new float[] { }, new float[] { })]
    [InlineData(new float[] { 1 }, new float[] { 1, 2 })]
    [InlineData(new float[] { 0 }, new float[] { 1 })]
    public void CosineSimilarityRejectsInvalidVectors(float[] left, float[] right)
    {
        Assert.Equal(-1d, VectorSearchService.Cosine(left, right));
    }

    [Fact]
    public void ChunkerOmitsWhitespaceAndPreservesContentOrder()
    {
        var chunks = DocumentChunker.Split("  alpha  beta  ", 20).ToList();

        Assert.Equal(["alpha  beta"], chunks);
    }

    [Fact]
    public void ChunkerRejectsInvalidSize()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DocumentChunker.Split("text", 0).ToList());
    }
}