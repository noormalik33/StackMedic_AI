using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StackMedicAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Services;
namespace StackMedicAI.API.Controllers;
[ApiController]
[Route("api/tests")]
[Authorize(Roles="Developer")]
public class TestingController(TestExecutionService service):ControllerBase
{
    [HttpPost("run")]
    public Task<TestResultDto> Run(RunTestRequest request,CancellationToken ct)=>service.RunAsync(UserId(),request.EndpointId,ct);
    [HttpGet("history")]
    public Task<List<TestResultDto>> History(CancellationToken ct)=>service.HistoryAsync(UserId(),ct);
    [HttpGet("history/page")]
    public async Task<HistoryPage> Page([FromServices] AppDbContext db, CancellationToken ct,
        int page = 0, string? search = null, string? result = null, string? source = null, string? sort = null)
    {
        if (page is < 0 or > 10000000 || search?.Length > 200) throw new ArgumentException();
        var user = UserId();
        var owned = from run in db.ApiTestRuns.AsNoTracking()
                    join e in db.ApiEndpoints on run.EndpointId equals e.Id
                    join p in db.Projects on e.ProjectId equals p.Id
                    where p.UserId == user
                    select new { Run = run, Project = p.Name, Endpoint = e.Name, e.HttpMethod, e.Url };
        var matches = owned;
        if (result is "Passed" or "Failed") matches = matches.Where(x => x.Run.IsPassed == (result == "Passed"));
        matches = source switch
        {
            "Automatic" => matches.Where(x => x.Run.RequestMetadata != null && x.Run.RequestMetadata.StartsWith(RunMetadata.Automatic)),
            "Manual" => matches.Where(x => x.Run.RequestMetadata != null && x.Run.RequestMetadata.StartsWith(RunMetadata.Manual)),
            "Unknown" => matches.Where(x => x.Run.RequestMetadata == null ||
                (!x.Run.RequestMetadata.StartsWith(RunMetadata.Automatic) && !x.Run.RequestMetadata.StartsWith(RunMetadata.Manual))),
            _ => matches
        };
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim().ToLowerInvariant();
            matches = matches.Where(x => x.Project.ToLower().Contains(text) || x.Endpoint.ToLower().Contains(text) ||
                x.HttpMethod.ToLower().Contains(text) || x.Url.ToLower().Contains(text) ||
                x.Run.Id.ToString().Contains(text) || x.Run.StatusCode.ToString()!.Contains(text) ||
                x.Run.ResponseSummary.ToLower().Contains(text) || x.Run.ExecutionStatus.ToLower().Contains(text) ||
                x.Run.ErrorCategory.ToLower().Contains(text));
        }
        var counts = await matches.GroupBy(_ => 1).Select(g => new
        {
            Matched = g.Count(), Passed = g.Count(x => x.Run.IsPassed), Total = owned.Count()
        }).SingleOrDefaultAsync(ct);
        if (counts == null) return new([], await owned.CountAsync(ct), 0, 0);
        var ordered = sort switch
        {
            "Slowest first" => matches.OrderByDescending(x => x.Run.ResponseTimeMs).ThenByDescending(x => x.Run.CreatedAt),
            "Fastest first" => matches.OrderBy(x => x.Run.ResponseTimeMs).ThenByDescending(x => x.Run.CreatedAt),
            "Oldest first" => matches.OrderBy(x => x.Run.CreatedAt),
            _ => matches.OrderByDescending(x => x.Run.CreatedAt)
        };
        var rows = await ordered.ThenByDescending(x => x.Run.Id).Skip(Math.Min(page,(counts.Matched-1)/10)*10)
            .Take(10).Select(x => new
            {
                x.Run, x.Project, x.Endpoint, x.HttpMethod, x.Url,
                Incident = db.Incidents.Where(i => i.TestRunId == x.Run.Id).OrderByDescending(i => i.CreatedAt)
                    .ThenByDescending(i => i.Id).Select(i => (Guid?)i.Id).FirstOrDefault()
            }).ToListAsync(ct);
        return new(rows.Select(x => TestExecutionService.ToDto(x.Run,
            RunMetadata.Describe(x.Run, x.Project, x.Endpoint, x.HttpMethod, x.Url), x.Incident)).ToList(),
            counts.Total, counts.Matched, counts.Passed);
    }

    [HttpGet("latest")]
    public async Task<List<TestResultDto>> Latest([FromServices] AppDbContext db, CancellationToken ct)
    {
        var user = UserId();
        var latest = await (from e in db.ApiEndpoints
            join p in db.Projects on e.ProjectId equals p.Id
            where p.UserId == user
            from r in db.ApiTestRuns.Where(r => r.EndpointId == e.Id)
                .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id).Take(1)
            select new { r.Id, r.EndpointId, r.StatusCode, r.ResponseTimeMs, r.IsPassed, r.ErrorCategory, r.CreatedAt })
            .ToListAsync(ct);
        return latest.Select(r => new TestResultDto(r.Id, r.EndpointId, r.StatusCode, r.ResponseTimeMs,
            r.IsPassed, "", r.ErrorCategory, CreatedAt: r.CreatedAt)).ToList();
    }

    private Guid UserId()=>Guid.TryParse(User.FindFirstValue("sub")??User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:throw new UnauthorizedAccessException();
}
