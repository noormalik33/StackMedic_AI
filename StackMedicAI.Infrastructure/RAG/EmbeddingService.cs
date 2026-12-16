using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using StackMedicAI.Application.Interfaces.Services;

namespace StackMedicAI.Infrastructure.RAG;

public sealed class EmbeddingService(HttpClient client, IConfiguration config) : IEmbeddingService
{
    private static readonly AI.Services.ProviderGuard Guard = new();
    public string Model => config["AI:EmbeddingModel"]?.Trim() ?? "";
    public Task<float[]> EmbedAsync(string text, CancellationToken ct = default) =>
        Guard.CallAsync(token => SendAsync(text, token), ct);

    private async Task<float[]> SendAsync(string text, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Embedding text is required.", nameof(text));
        var model = Model;
        var key = config["AI:ApiKey"];
        if (string.IsNullOrWhiteSpace(model)) throw new InvalidOperationException("AI:EmbeddingModel is not configured.");
        if (string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException("AI:ApiKey is not configured.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:embedContent");
        request.Headers.Add("x-goog-api-key", key);
        request.Content = JsonContent.Create(new { model = $"models/{model}", content = new { parts = new[] { new { text } } } });
        using var response = await client.SendAsync(request, timeout.Token);
        
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
        var values = json.RootElement.GetProperty("embedding").GetProperty("values").EnumerateArray().Select(x => x.GetSingle()).ToArray();
        if (!StoredVector.Valid(values)) throw new InvalidOperationException("Embedding provider returned an invalid vector.");
        return values;
    }
}