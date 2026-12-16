using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Domain.Enums;
using StackMedicAI.Domain.Rules;

namespace StackMedicAI.Application.Services;

public class IncidentService(
    IIncidentRepository repo,
    IProjectRepository projects,
    IEndpointRepository endpoints,
    ITestRunRepository runs,
    INotificationRepository notifications,
    IRealtimeService? realtime = null,
    IBackgroundQueue? diagnosticQueue = null,
    IRunHistoryReader? history = null)
{
    // Bounded locks serialize manual and monitoring transitions in this API process.
    private static readonly SemaphoreSlim[] Gates = Enumerable.Range(0, 128).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
    private static SemaphoreSlim Gate(Guid id) => Gates[(uint)id.GetHashCode() % Gates.Length];

    public async Task<Incident?> CreateForFailedRunAsync(ApiTestRun failedRun, CancellationToken ct = default)
    {
        var gate = Gate(failedRun.EndpointId);
        await gate.WaitAsync(ct);
        try { return await OpenAsync(failedRun, ct); }
        finally { gate.Release(); }
    }

    private async Task<Incident?> OpenAsync(ApiTestRun failedRun, CancellationToken ct)
    {
        if (failedRun.IsPassed)
            return null;

        var endpoint = await endpoints.GetAsync(failedRun.EndpointId, ct) ?? throw new KeyNotFoundException("Endpoint not found.");
        var project = await projects.GetAsync(endpoint.ProjectId, ct) ?? throw new KeyNotFoundException("Project not found.");
        if ((await repo.ActiveAsync(failedRun.EndpointId, runs, ct)).Count != 0)
            return null;

        var incident = new Incident
        {
            TestRunId = failedRun.Id,
            Summary = BuildSummary(failedRun)
        };
        await repo.AddAsync(incident, ct);
        var notification = NotificationDto.Create(project, endpoint, incident.Id, NotificationType.Failure,
            $"{endpoint.Name} failed a test. {incident.Summary}");
        await notifications.AddAsync(notification, ct);
        if (diagnosticQueue is not null) await diagnosticQueue.EnqueueAsync(incident.Id, ct);
        if (realtime is not null) await realtime.PublishNotificationAsync(project.UserId, NotificationDto.From(notification), ct);
        return incident;
    }

    public async Task<int> RecoverAsync(ApiTestRun passingRun, CancellationToken ct = default)
    {
        var gate = Gate(passingRun.EndpointId);
        await gate.WaitAsync(ct);
        try { return await RecoverActiveAsync(passingRun, ct); }
        finally { gate.Release(); }
    }

    private async Task<int> RecoverActiveAsync(ApiTestRun passingRun, CancellationToken ct)
    {
        if (!passingRun.IsPassed)
            return 0;

        var endpoint = await endpoints.GetAsync(passingRun.EndpointId, ct) ?? throw new KeyNotFoundException("Endpoint not found.");
        var project = await projects.GetAsync(endpoint.ProjectId, ct) ?? throw new KeyNotFoundException("Project not found.");
        var active = await repo.ActiveAsync(passingRun.EndpointId, runs, ct);

        foreach (var incident in active)
        {
            incident.Status = IncidentStatus.Resolved;
            await repo.UpdateAsync(incident, ct);
            var notification = NotificationDto.Create(project, endpoint, incident.Id, NotificationType.Recovery,
                $"{endpoint.Name} passed its recovery check.");
            await notifications.AddAsync(notification, ct);
            if (realtime is not null) await realtime.PublishNotificationAsync(project.UserId, NotificationDto.From(notification), ct);
        }
        return active.Count;
    }

    public async Task ResolveAsync(Guid userId, Guid id, bool verifiedRetestPassed, CancellationToken ct = default)
    {
        if (!IncidentResolutionRules.CanResolve(verifiedRetestPassed))
            throw new InvalidOperationException("Passing retest required");
        var incident = await OwnedAsync(userId, id, ct);
        incident.Status = IncidentStatus.Resolved;
        await repo.UpdateAsync(incident, ct);
    }

    public async Task<List<IncidentDto>> ListAsync(Guid userId, CancellationToken ct = default)
    {
        if (history != null) return await history.IncidentsAsync(userId, null, ct);
        var owned = (await projects.ListAsync(ct)).Where(x => x.UserId == userId).Select(x => x.Id).ToHashSet();
        var endpointIds = (await endpoints.ListAsync(ct)).Where(x => owned.Contains(x.ProjectId)).Select(x => x.Id).ToHashSet();
        var allRuns = await runs.ListAsync(ct);
        return (await repo.ListAsync(ct)).Where(i => allRuns.Any(r => r.Id == i.TestRunId && endpointIds.Contains(r.EndpointId)))
            .OrderByDescending(i => i.CreatedAt).Select(i => ToDto(i, allRuns)).ToList();
    }

    public async Task<IncidentDto> GetAsync(Guid userId, Guid id, CancellationToken ct = default)
    {
        if (history != null) return (await history.IncidentsAsync(userId, id, ct)).SingleOrDefault()
            ?? throw new KeyNotFoundException("Incident not found.");
        var incident = await OwnedAsync(userId, id, ct);
        return ToDto(incident, await runs.ListAsync(ct));
    }

    public static string ClassifySeverity(ApiTestRun result) =>
        result.ErrorCategory is "Timeout" or "Network" || result.StatusCode >= 500
            ? "Critical"
            : result.ErrorCategory == "Latency" || result.StatusCode == 429
                ? "Warning"
                : "Major";

    public static string BuildSummary(ApiTestRun result) => $"{ClassifySeverity(result)}: {result.ResponseSummary}";

    public async Task InvestigateAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var dto = await GetAsync(userId, id, ct);
        var gate = Gate(dto.EndpointId);
        await gate.WaitAsync(ct);
        try
        {
            var incident = await OwnedAsync(userId, id, ct);
            if (incident.Status != IncidentStatus.Open) return;
            incident.Status = IncidentStatus.Investigating;
            await repo.UpdateAsync(incident, ct);
        }
        finally { gate.Release(); }
        if (realtime != null) await realtime.WorkspaceChangedAsync(userId, ct);
    }

    private async Task<Incident> OwnedAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var incident = await repo.GetAsync(id, ct) ?? throw new KeyNotFoundException("Incident not found.");
        var run = await runs.GetAsync(incident.TestRunId, ct) ?? throw new KeyNotFoundException("Test run not found.");
        var endpoint = await endpoints.GetAsync(run.EndpointId, ct) ?? throw new KeyNotFoundException("Endpoint not found.");
        var project = await projects.GetAsync(endpoint.ProjectId, ct);
        if (project?.UserId != userId) throw new UnauthorizedAccessException();
        return incident;
    }

    private static IncidentDto ToDto(Incident incident, List<ApiTestRun> allRuns)
    {
        var run = allRuns.FirstOrDefault(x => x.Id == incident.TestRunId);
        var severity = run is null ? SeverityFromSummary(incident.Summary) : ClassifySeverity(run);
        return new(incident.Id, run?.EndpointId ?? Guid.Empty, incident.TestRunId, incident.Summary, severity, incident.Status.ToString(), incident.CreatedAt);
    }

    private static string SeverityFromSummary(string summary) =>
        summary.StartsWith("Critical:", StringComparison.OrdinalIgnoreCase) ? "Critical" :
        summary.StartsWith("Warning:", StringComparison.OrdinalIgnoreCase) ? "Warning" : "Major";
}
