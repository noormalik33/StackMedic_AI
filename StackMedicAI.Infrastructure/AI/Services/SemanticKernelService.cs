using Microsoft.Extensions.Configuration;
using Microsoft.SemanticKernel;
using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Infrastructure.AI.Plugins;

namespace StackMedicAI.Infrastructure.AI.Services;

public sealed class SemanticKernelService(IConfiguration configuration, IRagService rag) : IDiagnosticCompletionService
{
    private static readonly ProviderGuard Guard = new();
    public Task<string> CompleteAsync(string prompt, CancellationToken ct = default) =>
        Guard.CallAsync(token => InvokeAsync(prompt, token), ct);

    private async Task<string> InvokeAsync(string prompt, CancellationToken ct)
    {
        var kernel = Create();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        var result = await kernel.InvokePromptAsync("{{$input}}", new KernelArguments { ["input"] = prompt }, cancellationToken: timeout.Token);
        var text = result.ToString();
        if (string.IsNullOrWhiteSpace(text)) throw new InvalidOperationException("Gemini returned an empty response.");
        return text;
    }

    public Kernel Create()
    {
        var model = configuration["AI:ModelId"];
        var key = configuration["AI:ApiKey"];
        if (string.IsNullOrWhiteSpace(model)) throw new InvalidOperationException("AI:ModelId is not configured.");
        if (string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException("AI:ApiKey is not configured.");
        var builder = Kernel.CreateBuilder();
        builder.AddGoogleAIGeminiChatCompletion(model, key);
        var kernel = builder.Build();
        kernel.Plugins.AddFromObject(new ApiDiagnosticPlugin());
        kernel.Plugins.AddFromObject(new KnowledgePlugin(rag));
        kernel.Plugins.AddFromObject(new PerformancePlugin());
        return kernel;
    }
}