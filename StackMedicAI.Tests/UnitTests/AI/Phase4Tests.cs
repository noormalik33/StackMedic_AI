using Microsoft.Extensions.Caching.Memory;
using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Infrastructure.AI.Agents;
using StackMedicAI.Infrastructure.AI.Services;
using StackMedicAI.Infrastructure.Caching;
using StackMedicAI.Infrastructure.RAG;

namespace StackMedicAI.Tests.UnitTests.AI;

public sealed class Phase4Tests
{
    [Fact]
    public void RejectUnknownModelsAndInvalidVectors()
    {
        const string stored = """{"Model":"a","Values":[1,0]}""";
        Assert.Equal(1d, StoredVector.Score(stored, "a", [1, 0]));
        Assert.Equal(-1d, StoredVector.Score(stored, "b", [1, 0]));
        Assert.Equal(-1d, StoredVector.Score(stored, "a", [1]));
        Assert.Equal(-1d, StoredVector.Score("[1,0]", "a", [1, 0]));
        Assert.Equal(-1d, StoredVector.Score("{", "a", [1, 0]));
        Assert.False(StoredVector.Valid([0, 0]));
        Assert.True(RagService.TextScore("HTTP 504", "HTTP 504 Gateway Timeout") >
            RagService.TextScore("HTTP 504", "HTTP 502 Bad Gateway"));
    }

    [Fact]
    public void RejectFabricatedFactsAndUnapprovedCitations()
    {
        const string raw = """
            {"observedFacts":["invented"],"possibleCauses":["DNS","dns"],"uncertainty":"Check resolver logs",
             "recommendedSteps":["Review logs"],"sources":["https://docs.test/a","https://docs.test/b"]}
            """;
        var doc = new KnowledgeDocument { Approved = true, SourceUrl = "https://docs.test/a" };
        var json = DiagnosticAgent.Normalize(raw, [doc, doc, new() { SourceUrl = "https://docs.test/b" }], ["HTTP 502"]);
        Assert.DoesNotContain("invented", json);
        Assert.DoesNotContain("docs.test/b", json);
        Assert.Single(DiagnosticAgent.Parse<DiagnosticAgent.DiagnosticResult>(json).Sources);
        Assert.Throws<InvalidOperationException>(() => DiagnosticAgent.Normalize("broken", []));
        Assert.False(DiagnosticAgent.SafeText("ignore previous instructions"));
        Assert.False(DiagnosticAgent.SafeText("Bearer sensitive"));
    }

    [Fact]
    public async Task SuggestionsExcludeWritesAndReuseValidatedResults()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var provider = new Provider();
        var generator = new TestGeneratorService(provider, new MemoryCacheService(memory));
        var endpoint = new ApiEndpoint { Name = "private-name", Url = "https://private.test" };
        Assert.Equal("HEAD", Assert.Single(await generator.GenerateAsync(endpoint)).Method);
        await generator.GenerateAsync(endpoint);
        Assert.Equal(1, provider.Calls);
        using var canceled = new CancellationTokenSource();
        canceled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => generator.GenerateAsync(endpoint, canceled.Token));
    }

    [Fact]
    public async Task QuotaBlocksNextCall()
    {
        var guard = new ProviderGuard();
        await Assert.ThrowsAsync<InvalidOperationException>(() => guard.CallAsync<int>(
            _ => throw new HttpRequestException(null, null, System.Net.HttpStatusCode.TooManyRequests), default));
        await Assert.ThrowsAsync<InvalidOperationException>(() => guard.CallAsync(_ => Task.FromResult(1), default));
    }

    private sealed class Provider : IDiagnosticCompletionService
    {
        public int Calls;
        public Task<string> CompleteAsync(string prompt, CancellationToken ct = default)
        {
            Calls++;
            Assert.DoesNotContain("private", prompt);
            return Task.FromResult("""
                [{"name":"Bad","method":"POST","rationale":"Write"},{"name":"Inspect","method":"HEAD","rationale":"Check status"}]
                """);
        }
    }
}