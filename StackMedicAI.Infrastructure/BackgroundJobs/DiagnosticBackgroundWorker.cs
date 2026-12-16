using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Application.Services;

namespace StackMedicAI.Infrastructure.BackgroundJobs;

public class DiagnosticBackgroundWorker(IBackgroundQueue queue, IServiceScopeFactory scopes,
    ILogger<DiagnosticBackgroundWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            Guid id;
            try { id = await queue.DequeueAsync(ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                log.LogWarning("Diagnostic dequeue failed ({Type})", ex.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(2), ct);
                continue;
            }
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<DiagnosticService>().ProcessAsync(id, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                log.LogWarning("Diagnostic job {Id} failed ({Type})", id, ex.GetType().Name);
            }
            finally { queue.Complete(id); }
        }
    }
}
