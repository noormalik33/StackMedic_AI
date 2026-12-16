using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Domain.Enums;

namespace StackMedicAI.Infrastructure.BackgroundJobs;

public sealed class ApiHealthWorker(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<ApiHealthWorker> log) : BackgroundService
{
    private readonly SemaphoreSlim cycleGate = new(1, 1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pollSeconds = Math.Clamp(configuration.GetValue("Monitoring:PollSeconds", 10), 5, 300);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(pollSeconds));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                if (!await cycleGate.WaitAsync(0, stoppingToken))
                    continue;

                try { await CheckDueAsync(stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex) { log.LogError(ex, "API health monitoring cycle failed"); }
                finally { cycleGate.Release(); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    private async Task CheckDueAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var endpointRepository = scope.ServiceProvider.GetRequiredService<IEndpointRepository>();
        var endpoints = await endpointRepository.MonitoredAsync(ct);
        var maxConcurrency = Math.Clamp(configuration.GetValue("Monitoring:MaxConcurrency", 4), 1, 32);
        await Parallel.ForEachAsync(endpoints, new ParallelOptions { MaxDegreeOfParallelism = maxConcurrency, CancellationToken = ct },
            (endpoint, token) => CheckEndpointSafelyAsync(endpoint, token));
    }

    private async ValueTask CheckEndpointSafelyAsync(ApiEndpoint endpoint, CancellationToken ct)
    {
        try { await CheckEndpointAsync(endpoint, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { log.LogError(ex, "Monitoring failed for endpoint {EndpointId}", endpoint.Id); }
    }

    private async Task CheckEndpointAsync(ApiEndpoint endpoint, CancellationToken ct)
    {
        if (!endpoint.MonitoringEnabled || !IsSafeMethod(endpoint.HttpMethod)) return;
        var now = DateTime.UtcNow;
        var interval = TimeSpan.FromSeconds(Math.Clamp(endpoint.MonitoringIntervalSeconds, 30, 86400));
        if (endpoint.LastMonitoredAt.HasValue && now - endpoint.LastMonitoredAt.Value < interval) return;

        using var scope = scopes.CreateScope();
        var endpoints = scope.ServiceProvider.GetRequiredService<IEndpointRepository>();
        var projects = scope.ServiceProvider.GetRequiredService<IProjectRepository>();
        var cache = scope.ServiceProvider.GetRequiredService<ICacheService>();
        var runs = scope.ServiceProvider.GetRequiredService<ITestRunRepository>();
        var monitoring = scope.ServiceProvider.GetRequiredService<IMonitoringService>();
        var incidentService = scope.ServiceProvider.GetRequiredService<StackMedicAI.Application.Services.IncidentService>();

        endpoint.LastMonitoredAt = now;
        await endpoints.UpdateAsync(endpoint, ct);
        var result = await monitoring.CheckAsync(endpoint, ct);
        await runs.AddAsync(result, ct);
        var project = await projects.GetAsync(endpoint.ProjectId, ct);
        if (project is not null) cache.Remove($"dashboard:{project.UserId}");

        if (result.IsPassed)
        {
            await incidentService.RecoverAsync(result, ct);
            return;
        }

        await incidentService.CreateForFailedRunAsync(result, ct);
    }

    private static bool IsSafeMethod(string method) => method.Equals("GET", StringComparison.OrdinalIgnoreCase) || method.Equals("HEAD", StringComparison.OrdinalIgnoreCase);
}
