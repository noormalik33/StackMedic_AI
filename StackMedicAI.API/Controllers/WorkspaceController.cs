using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Services;
using StackMedicAI.Infrastructure.Persistence;
using StackMedicAI.Infrastructure.ApiTesting;
using StackMedicAI.Infrastructure.AI.Services;
namespace StackMedicAI.API.Controllers;
[Authorize,ApiController,Route("api")]
public class WorkspaceController(AppDbContext db,DashboardService dashboard,TestGeneratorService generator):ControllerBase {
Guid UserId=>Guid.Parse(User.FindFirst("sub")!.Value);
IQueryable<StackMedicAI.Domain.Entities.ApiEndpoint> OwnedEndpoints(){var userId=UserId;return db.ApiEndpoints.Where(e=>db.Projects.Any(p=>p.Id==e.ProjectId&&p.UserId==userId));}
[HttpGet("diagnostics")]
[Authorize(Roles = "Developer")]
public Task<List<DiagnosticDto>> Diagnostics(
    [FromServices] StackMedicAI.Application.Interfaces.Repositories.IRunHistoryReader history,
    [FromQuery] Guid? incidentId, CancellationToken ct) =>
    history.DiagnosticsAsync(UserId, incidentId, ct);
[HttpGet("knowledge/documents")] public Task<List<KnowledgeDto>> Knowledge(CancellationToken ct)=>db.KnowledgeDocuments.Where(x=>x.Approved).OrderBy(x=>x.Title).Select(x=>new KnowledgeDto(x.Id,x.Title,x.SourceUrl,x.Content.Substring(0,1200))).ToListAsync(ct);
[HttpGet("testcases")] public Task<List<TestCaseDto>> Cases(CancellationToken ct){var ids=OwnedEndpoints().Select(e=>e.Id);return db.TestCases.Where(x=>ids.Contains(x.EndpointId)).Select(x=>new TestCaseDto(x.Id,x.Name,x.ExpectedStatusCode)).ToListAsync(ct);}
[Authorize(Roles="Developer"), HttpPost("ai/generate-tests")] public async Task<IActionResult> Generate(RunTestRequest request,CancellationToken ct){var e=await OwnedEndpoints().FirstOrDefaultAsync(x=>x.Id==request.EndpointId,ct);return e==null?NotFound():Ok(await generator.GenerateAsync(e,ct));}
[Authorize(Roles="Developer"), HttpGet("dashboard/stats")] public Task<DashboardDto> Dashboard(CancellationToken ct)=>dashboard.GetAsync(UserId,ct);
}

