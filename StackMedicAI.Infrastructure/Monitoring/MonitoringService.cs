using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Application.Services;
using StackMedicAI.Domain.Entities;

namespace StackMedicAI.Infrastructure.Monitoring;

public class MonitoringService(IApiTestingService tester) : IMonitoringService
{
    public async Task<ApiTestRun> CheckAsync(ApiEndpoint endpoint, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!endpoint.MonitoringEnabled)
            throw new InvalidOperationException("Monitoring is disabled for this endpoint.");
        if (!IsSafeMethod(endpoint.HttpMethod))
            throw new ArgumentException("Only GET and HEAD endpoints can be monitored.", nameof(endpoint));
        var run = await tester.RunAsync(endpoint, ct);
        run.RequestMetadata = RunMetadata.Capture(endpoint, automatic: true);
        return run;
    }

    private static bool IsSafeMethod(string method) =>
        method.Equals("GET", StringComparison.OrdinalIgnoreCase) ||
        method.Equals("HEAD", StringComparison.OrdinalIgnoreCase);
}
