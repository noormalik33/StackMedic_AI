using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Services;
namespace StackMedicAI.API.Controllers;
[ApiController,Route("api/incidents"),Authorize(Roles="Developer")]
public class IncidentsController(IncidentService service,TestExecutionService tests):ControllerBase
{
    [HttpGet] public Task<List<IncidentDto>> List(CancellationToken ct)=>service.ListAsync(UserId(),ct);
    [HttpGet("{id:guid}")] public Task<IncidentDto> Get(Guid id,CancellationToken ct)=>service.GetAsync(UserId(),id,ct);
    [HttpPost("{id:guid}/investigate")]
    public async Task<IActionResult> Investigate(Guid id, CancellationToken ct)
    {
        await service.InvestigateAsync(UserId(), id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/resolve")]
    public async Task<IActionResult> Resolve(Guid id, CancellationToken ct)
    {
        var incident = await service.GetAsync(UserId(), id, ct);
        if (incident.Status == "Resolved") return NoContent();
        // TestExecutionService already runs the shared recovery path on success.
        var result = await tests.RunAsync(UserId(), incident.EndpointId, ct);
        return result.IsPassed ? NoContent() : Conflict("The retest failed.");
    }
    private Guid UserId()=>Guid.TryParse(User.FindFirstValue("sub")??User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:throw new UnauthorizedAccessException();
}
