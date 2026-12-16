using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Infrastructure.AI.Agents;

namespace StackMedicAI.Infrastructure.AI.Services;

public class TestGeneratorService(IDiagnosticCompletionService completion, ICacheService cache)
{
    private static readonly SemaphoreSlim[] Gates = Enumerable.Range(0, 32).Select(_ => new SemaphoreSlim(1)).ToArray();

    public async Task<List<TestSuggestionDto>> GenerateAsync(ApiEndpoint endpoint, CancellationToken ct = default)
    {
        var method = endpoint.HttpMethod is "GET" or "HEAD" or "OPTIONS" ? endpoint.HttpMethod : "other";
        var key = $"suggest:{endpoint.ProjectId}:{endpoint.Id}:{method}:{endpoint.ExpectedStatusCode}:{endpoint.ResponseThresholdMs}";
        var gate = Gates[(uint)endpoint.Id.GetHashCode() % Gates.Length];
        await gate.WaitAsync(ct);
        try
        {
            if (cache.Get<List<TestSuggestionDto>>(key) is { } hit) return hit;
            var prompt = "Return a JSON array only, up to five read-only inspection ideas. Each item has name, method " +
                "(GET, HEAD or OPTIONS only), rationale. Never include URLs, commands, secrets, request content or writes. " +
                $"Registered method {method}, expected HTTP {endpoint.ExpectedStatusCode}, threshold {endpoint.ResponseThresholdMs} ms. " +
                "Do not assume alternate methods are supported. Do not execute anything.";
            var items = DiagnosticAgent.Parse<List<TestSuggestionDto>>(await completion.CompleteAsync(prompt, ct));
            ct.ThrowIfCancellationRequested();
            var valid = items.Where(x => x != null && x.Method is "GET" or "HEAD" or "OPTIONS" &&
                DiagnosticAgent.SafeText(x.Name, 100) && DiagnosticAgent.SafeText(x.Rationale))
                .DistinctBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase).Take(5).ToList();
            if (valid.Count == 0) throw new InvalidOperationException("No usable suggestions.");
            cache.Set(key, valid, TimeSpan.FromMinutes(5));
            return valid;
        }
        finally { gate.Release(); }
    }
}