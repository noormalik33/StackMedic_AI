using Microsoft.EntityFrameworkCore;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Services;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Infrastructure.Persistence;

namespace StackMedicAI.Infrastructure.Repositories;

public sealed class RunHistoryReader(AppDbContext db) : IRunHistoryReader
{
    private sealed class OwnedRun
    {
        public required ApiTestRun Run { get; init; }
        public required string Project { get; init; }
        public Guid ProjectId { get; init; }
        public required string Endpoint { get; init; }
        public required string Method { get; init; }
        public required string Url { get; init; }
    }

    private IQueryable<OwnedRun> Owned(Guid userId) =>
        from run in db.ApiTestRuns.AsNoTracking()
        join endpoint in db.ApiEndpoints on run.EndpointId equals endpoint.Id
        join project in db.Projects on endpoint.ProjectId equals project.Id
        where project.UserId == userId
        select new OwnedRun
        {
            Run = run, Project = project.Name, ProjectId = project.Id, Endpoint = endpoint.Name,
            Method = endpoint.HttpMethod, Url = endpoint.Url
        };

    public async Task<List<TestResultDto>> HistoryAsync(Guid userId, CancellationToken ct)
    {
        var rows = await (from row in Owned(userId)
                          orderby row.Run.CreatedAt descending, row.Run.Id descending
                          select new
                          {
                              Row = row,
                              IncidentId = db.Incidents.Where(i => i.TestRunId == row.Run.Id)
                                  .OrderByDescending(i => i.CreatedAt).ThenByDescending(i => i.Id)
                                  .Select(i => (Guid?)i.Id).FirstOrDefault()
                          }).ToListAsync(ct);

        return rows.Select(x => TestExecutionService.ToDto(x.Row.Run,
            RunMetadata.Describe(x.Row.Run, x.Row.Project, x.Row.Endpoint, x.Row.Method, x.Row.Url),
            x.IncidentId)).ToList();
    }

    public async Task<List<IncidentDto>> IncidentsAsync(Guid userId, Guid? id, CancellationToken ct)
    {
        var rows = await (from row in Owned(userId)
                          join incident in db.Incidents.AsNoTracking() on row.Run.Id equals incident.TestRunId
                          where id == null || incident.Id == id
                          orderby incident.CreatedAt descending, incident.Id descending
                          select new
                          {
                              Incident = incident, row.Project, row.Endpoint, row.Method, row.Url, row.ProjectId,
                              Run = new ApiTestRun
                              {
                                  Id = row.Run.Id, EndpointId = row.Run.EndpointId, CreatedAt = row.Run.CreatedAt,
                                  RequestMetadata = row.Run.RequestMetadata, StatusCode = row.Run.StatusCode,
                                  ResponseTimeMs = row.Run.ResponseTimeMs, ErrorCategory = row.Run.ErrorCategory
                              },
                              Report = db.DiagnosticReports.Where(d => d.IncidentId == incident.Id)
                                  .OrderByDescending(d => d.CreatedAt).ThenByDescending(d => d.Id)
                                  .Select(d => new { d.Id, d.Status }).FirstOrDefault()
                          }).ToListAsync(ct);
        var recoveries = await db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId && n.Type == StackMedicAI.Domain.Enums.NotificationType.Recovery)
            .ToListAsync(ct);
        var times = recoveries.Select(NotificationDto.From).Where(n => n.IncidentId.HasValue)
            .GroupBy(n => n.IncidentId!.Value).ToDictionary(g => g.Key, g => g.Min(n => n.CreatedAt));
        return rows.Select(x => new IncidentDto(x.Incident.Id, x.Run.EndpointId, x.Run.Id, x.Incident.Summary,
            IncidentService.ClassifySeverity(x.Run), x.Incident.Status.ToString(), x.Incident.CreatedAt,
            RunMetadata.Describe(x.Run, x.Project, x.Endpoint, x.Method, x.Url), x.Run.ErrorCategory,
            times.GetValueOrDefault(x.Incident.Id), x.ProjectId, x.Report?.Id, x.Report?.Status.ToString())).ToList();
    }

    public async Task<List<DiagnosticDto>> DiagnosticsAsync(Guid userId, Guid? incidentId, CancellationToken ct)
    {
        // Keep incidents visible while the diagnostic job is queued. A retry can create another report.
        var query = from row in Owned(userId)
                    join incident in db.Incidents on row.Run.Id equals incident.TestRunId
                    where incidentId == null || incident.Id == incidentId
                    join report in db.DiagnosticReports.AsNoTracking() on incident.Id equals report.IncidentId into reports
                    from report in reports.DefaultIfEmpty()
                    orderby ((DateTime?)report.CreatedAt ?? incident.CreatedAt) descending, incident.Id descending, report.Id descending
                    select new
                    {
                        Report = report, IncidentId = incident.Id, incident.Summary, IncidentCreatedAt = incident.CreatedAt,
                        row.Project, row.Endpoint, row.Method, row.Url,
                        Run = new ApiTestRun
                        {
                            Id = row.Run.Id, EndpointId = row.Run.EndpointId, CreatedAt = row.Run.CreatedAt,
                            RequestMetadata = row.Run.RequestMetadata, StatusCode = row.Run.StatusCode,
                            ResponseTimeMs = row.Run.ResponseTimeMs
                        }
                    };

        var rows = await (incidentId.HasValue ? query : query.Take(100)).ToListAsync(ct);
        return rows.Select(x => new DiagnosticDto(x.Report?.Id, x.IncidentId,
            x.Report?.Status.ToString() ?? "No report yet", x.Report?.Analysis, x.Report?.SourcesJson,
            x.Report?.CreatedAt, RunMetadata.Describe(x.Run, x.Project, x.Endpoint, x.Method, x.Url),
            x.Summary, x.IncidentCreatedAt)).ToList();
    }
}
