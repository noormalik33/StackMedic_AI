using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Services;
namespace StackMedicAI.API.Controllers;
[ApiController]
[Route("api/projects")]
[Authorize(Roles="Developer")]
public class ProjectsController(ProjectService service):ControllerBase
{
    [HttpGet] public Task<List<ProjectDto>> List(CancellationToken ct)=>service.ListAsync(UserId(),ct);
    [HttpGet("{id:guid}")] public Task<ProjectDto> Get(Guid id,CancellationToken ct)=>service.GetAsync(UserId(),id,ct);
    [HttpPost] public async Task<ActionResult<ProjectDto>> Create(CreateProjectRequest request,CancellationToken ct){var created=await service.CreateAsync(UserId(),request,ct);return CreatedAtAction(nameof(Get),new {id=created.Id},created);}
    [HttpPut("{id:guid}")] public Task<ProjectDto> Update(Guid id,CreateProjectRequest request,CancellationToken ct)=>service.UpdateAsync(UserId(),id,request,ct);
    [HttpDelete("{id:guid}")] public async Task<IActionResult> Delete(Guid id,CancellationToken ct){await service.DeleteAsync(UserId(),id,ct);return NoContent();}
    private Guid UserId()=>Guid.TryParse(User.FindFirstValue("sub")??User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:throw new UnauthorizedAccessException();
}
