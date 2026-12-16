namespace StackMedicAI.Application.Interfaces.Services;

public interface IDiagnosticCompletionService
{
    Task<string> CompleteAsync(string prompt, CancellationToken ct = default);
}
