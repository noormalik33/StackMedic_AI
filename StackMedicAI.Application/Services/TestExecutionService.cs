using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Domain.Entities;

namespace StackMedicAI.Application.Services;

public class TestExecutionService(IEndpointRepository endpoints, IProjectRepository projects,
    ITestRunRepository runs, IApiTestingService tester, ICacheService cache,
    IncidentService incidents, IRealtimeService realtime, IRunHistoryReader history)
{
    public async Task<TestResultDto> RunAsync(Guid userId, Guid endpointId, CancellationToken ct = default)
    {
        var endpoint = await endpoints.GetAsync(endpointId, ct) ?? throw new KeyNotFoundException();
        var project = await projects.GetAsync(endpoint.ProjectId, ct);
        if (project?.UserId != userId) throw new UnauthorizedAccessException();

        var run = await tester.RunAsync(endpoint, ct);
        run.RequestMetadata = RunMetadata.Capture(endpoint, automatic: false);
        await runs.AddAsync(run, ct);
        Guid? incidentId = null;
        if (!run.IsPassed) incidentId = (await incidents.CreateForFailedRunAsync(run, ct))?.Id;
        else await incidents.RecoverAsync(run, ct);

        var dto = ToDto(run, RunMetadata.Describe(run, project.Name, endpoint.Name, endpoint.HttpMethod, endpoint.Url), incidentId);
        await realtime.PublishAsync(userId, dto, ct);
        cache.Remove($"dashboard:{userId}");
        return dto;
    }

    public Task<List<TestResultDto>> HistoryAsync(Guid userId, CancellationToken ct = default) =>
        history.HistoryAsync(userId, ct);

    public static TestResultDto ToDto(ApiTestRun run, RunContextDto context, Guid? incidentId) =>
        new(run.Id, run.EndpointId, run.StatusCode, run.ResponseTimeMs, run.IsPassed,
            run.ResponseSummary, run.ErrorCategory, run.ExecutionStatus, run.ResponseBody,
            run.ErrorDetails, run.LatencyMs, context.UsesCurrentEndpoint ? null : $"{context.HttpMethod} {context.ApiUrl}",
            run.CreatedAt, context, run.IsPassed ? null : incidentId);
}
