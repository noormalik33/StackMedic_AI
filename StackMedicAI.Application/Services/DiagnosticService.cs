using System.Text.Json;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Domain.Enums;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Interfaces.Services;

namespace StackMedicAI.Application.Services;

public class DiagnosticService(IIncidentRepository incidents, ITestRunRepository runs, IDiagnosticRepository reports,
    IAiDiagnosticService ai, IEndpointRepository endpoints, IProjectRepository projects,
    INotificationRepository notifications, IRealtimeService realtime)
{
    public async Task ProcessAsync(Guid id, CancellationToken ct = default)
    {
        var incident = await incidents.GetAsync(id, ct) ?? throw new KeyNotFoundException();
        var run = await runs.GetAsync(incident.TestRunId, ct) ?? throw new KeyNotFoundException();
        var endpoint = await endpoints.GetAsync(run.EndpointId, ct) ?? throw new KeyNotFoundException();
        var project = await projects.GetAsync(endpoint.ProjectId, ct) ?? throw new KeyNotFoundException();
        if (await reports.LatestAsync(id, ct) is { Status: not DiagnosticStatus.Failed }) return;

        var report = new DiagnosticReport { IncidentId = id, Status = DiagnosticStatus.Processing };
        await reports.AddAsync(report, ct);
        try
        {
            report.Analysis = await ai.DiagnoseIncidentAsync(incident, run, ct);
            using var json = JsonDocument.Parse(report.Analysis);
            report.SourcesJson = json.RootElement.TryGetProperty("sources", out var sources) ? sources.GetRawText() : "[]";
            report.Status = DiagnosticStatus.Completed;
        }
        catch (Exception ex)
        {
            report.Status = DiagnosticStatus.Failed;
            report.Analysis = ex switch
            {
                OperationCanceledException => "Generation interrupted.",
                TimeoutException => "Generation timed out.",
                InvalidOperationException { Message: "Provider quota reached." or "Provider cooling down." }
                    => "Provider temporarily unavailable.",
                _ => "Diagnostic generation failed."
            };
            report.SourcesJson = "[]";
        }

        // A graceful worker shutdown must not strand a processing record.
        await reports.UpdateAsync(report, CancellationToken.None);
        if (report.Status == DiagnosticStatus.Completed)
        {
            var alert = NotificationDto.Create(project, endpoint, id, NotificationType.DiagnosticReady,
                $"The diagnostic report for {endpoint.Name} is ready.", report.Id);
            await notifications.AddAsync(alert, CancellationToken.None);
            await realtime.PublishNotificationAsync(project.UserId, NotificationDto.From(alert), ct);
        }
        else await realtime.WorkspaceChangedAsync(project.UserId, ct);
    }
}
