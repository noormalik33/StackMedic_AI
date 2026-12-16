using System.Net;
using Microsoft.SemanticKernel;

namespace StackMedicAI.Infrastructure.AI.Services;

// A process-wide cooldown per provider operation. No automatic retries on paid calls.
public sealed class ProviderGuard
{
    private readonly SemaphoreSlim gate = new(2);
    private long blockedUntil;

    public async Task<T> CallAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!await gate.WaitAsync(0, ct)) throw new InvalidOperationException("Provider busy.");
        try
        {
            if (Environment.TickCount64 < Interlocked.Read(ref blockedUntil))
                throw new InvalidOperationException("Provider cooling down.");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            try { return await operation(timeout.Token); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                Interlocked.Exchange(ref blockedUntil, Environment.TickCount64 + 15000);
                throw new TimeoutException("Provider timed out.");
            }
            catch (Exception ex) when (IsQuota(ex))
            {
                Interlocked.Exchange(ref blockedUntil, Environment.TickCount64 + 60000);
                throw new InvalidOperationException("Provider quota reached.");
            }
        }
        finally { gate.Release(); }
    }

    private static bool IsQuota(Exception? ex)
    {
        for (; ex != null; ex = ex.InnerException)
            if (ex is HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests }
                or HttpOperationException { StatusCode: HttpStatusCode.TooManyRequests } ||
                ex.Message.Contains("RESOURCE_EXHAUSTED", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}