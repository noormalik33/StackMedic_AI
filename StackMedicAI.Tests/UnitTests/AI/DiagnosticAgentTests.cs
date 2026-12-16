using System.Text.Json;
using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Infrastructure.AI.Agents;

namespace StackMedicAI.Tests.UnitTests.AI;

public sealed class DiagnosticAgentTests
{
    [Fact]
    public async Task MockedProviderProducesStructuredSourceValidatedResult()
    {
        var source = new KnowledgeDocument { Approved = true, Title = "HTTP guide", SourceUrl = "https://docs.example.test/http", Content = "Status guidance" };
        var provider = new FakeProvider("{\"possibleCauses\":[\"Upstream failure\"],\"severity\":\"Critical\",\"recommendedSteps\":[\"Check service health\"],\"uncertainty\":\"Status alone is not proof\",\"sources\":[\"https://docs.example.test/http\",\"https://evil.example.test\"]}");
        var agent = new DiagnosticAgent(provider, new FakeRag(source));

        var json = await agent.RunAsync(new ApiTestRun { StatusCode = 503, ErrorCategory = "Http", ResponseSummary = "service unavailable" });
        using var document = JsonDocument.Parse(json);

        Assert.Equal("Critical", document.RootElement.GetProperty("severity").GetString());
        Assert.Single(document.RootElement.GetProperty("sources").EnumerateArray());
        Assert.DoesNotContain("Authorization", provider.Prompt, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task IncompleteProviderResultFailsDeterministically()
    {
        var agent = new DiagnosticAgent(new FakeProvider("{\"possibleCauses\":[],\"severity\":\"Major\",\"recommendedSteps\":[],\"uncertainty\":\"\",\"sources\":[]}"), new FakeRag());
        await Assert.ThrowsAsync<InvalidOperationException>(() => agent.RunAsync(new ApiTestRun()));
    }

    private sealed class FakeProvider(string response) : IDiagnosticCompletionService
    {
        public string Prompt { get; private set; } = "";
        public Task<string> CompleteAsync(string prompt, CancellationToken ct = default) { Prompt = prompt; ct.ThrowIfCancellationRequested(); return Task.FromResult(response); }
    }

    private sealed class FakeRag(KnowledgeDocument? source = null) : IRagService
    {
        public Task<IReadOnlyList<KnowledgeDocument>> SearchAsync(string query, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<KnowledgeDocument>>(source is null ? [] : [source]);
    }
}
