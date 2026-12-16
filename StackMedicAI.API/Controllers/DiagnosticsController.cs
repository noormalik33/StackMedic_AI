using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Services;
using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Domain.Enums;

namespace StackMedicAI.API.Controllers;

[ApiController, Route("api/diagnostics"), Authorize(Roles = "Developer")]
public sealed class DiagnosticsController(IDiagnosticRepository reports, IIncidentRepository incidents, ITestRunRepository runs, IEndpointRepository endpoints, IProjectRepository projects) : ControllerBase
{
    [HttpGet("{incidentId:guid}")]
    public async Task<DiagnosticReportDto> Get(Guid incidentId, CancellationToken ct)
    {
        var userId = UserId();
        var incident = await incidents.GetAsync(incidentId, ct) ?? throw new KeyNotFoundException("Incident not found.");
        var run = await runs.GetAsync(incident.TestRunId, ct) ?? throw new KeyNotFoundException("Test run not found.");
        var endpoint = await endpoints.GetAsync(run.EndpointId, ct) ?? throw new KeyNotFoundException("Endpoint not found.");
        var project = await projects.GetAsync(endpoint.ProjectId, ct);
        if (project?.UserId != userId) throw new UnauthorizedAccessException();
        var report = await reports.LatestAsync(incidentId, ct);
        if (report is null) throw new KeyNotFoundException("Diagnostic report is pending.");
        return new(report.Id, report.IncidentId, report.Status.ToString(), report.Analysis, report.SourcesJson,
            report.CreatedAt, RunMetadata.Describe(run, project.Name, endpoint.Name, endpoint.HttpMethod, endpoint.Url));
    }

    [HttpPost("{incidentId:guid}/generate")]
    public async Task<IActionResult> Generate(Guid incidentId, [FromServices] IncidentService service,
        [FromServices] IBackgroundQueue queue, CancellationToken ct)
    {
        await service.GetAsync(UserId(), incidentId, ct);
        var queued = await queue.TryRetryAsync(incidentId,
            async () => await reports.LatestAsync(incidentId, ct) == null, ct);
        return queued ? Accepted() : Conflict("Queue busy or report already requested.");
    }

    [HttpPost("{incidentId:guid}/retry/{reportId:guid}")]
    public async Task<IActionResult> Retry(Guid incidentId, Guid reportId, [FromServices] IncidentService service,
        [FromServices] IBackgroundQueue queue, CancellationToken ct)
    {
        await service.GetAsync(UserId(), incidentId, ct);
        var queued = await queue.TryRetryAsync(incidentId, async () =>
            await reports.LatestAsync(incidentId, ct) is { Status: DiagnosticStatus.Failed } latest &&
            latest.Id == reportId && latest.CreatedAt <= DateTime.UtcNow.AddSeconds(-30), ct);
        return queued ? Accepted() : Conflict("Refresh to check the latest diagnostic attempt.");
    }

    private Guid UserId() => Guid.TryParse(User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : throw new UnauthorizedAccessException();
}
