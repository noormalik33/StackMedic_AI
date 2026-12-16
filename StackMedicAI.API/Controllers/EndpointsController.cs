using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Services;
namespace StackMedicAI.API.Controllers;
[ApiController]
[Route("api/endpoints")]
[Authorize(Roles="Developer")]
public class EndpointsController(EndpointService service):ControllerBase
{
    [HttpGet] public Task<List<EndpointDto>> List([FromQuery]Guid? projectId,CancellationToken ct)=>service.ListAsync(UserId(),projectId,ct);
    [HttpPost] public Task<EndpointDto> Create(CreateEndpointRequest request,CancellationToken ct)=>service.CreateAsync(UserId(),request,ct);
    [HttpPut("{id:guid}")] public Task<EndpointDto> Update(Guid id,CreateEndpointRequest request,CancellationToken ct)=>service.UpdateAsync(UserId(),id,request,ct);
    [HttpDelete("{id:guid}")] public async Task<IActionResult> Delete(Guid id,CancellationToken ct){await service.DeleteAsync(UserId(),id,ct);return NoContent();}
    private Guid UserId()=>Guid.TryParse(User.FindFirstValue("sub")??User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:throw new UnauthorizedAccessException();
}
