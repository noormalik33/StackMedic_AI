using System.Security.Claims; using Microsoft.AspNetCore.Authorization; using Microsoft.AspNetCore.Mvc; using StackMedicAI.Application.DTOs; using StackMedicAI.Application.Services;
namespace StackMedicAI.API.Controllers;
[ApiController,Route("api/monitoring"),Authorize(Roles="Developer")]
public class MonitoringController(EndpointService service):ControllerBase
{
 [HttpGet("health")] public Task<List<EndpointDto>> List(CancellationToken ct)=>service.ListAsync(UserId(),null,ct);
 [HttpPut("{id:guid}")] public Task<EndpointDto> Configure(Guid id,MonitoringConfigRequest request,CancellationToken ct)=>service.ConfigureMonitoringAsync(UserId(),id,request,ct);
 private Guid UserId()=>Guid.TryParse(User.FindFirstValue("sub")??User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:throw new UnauthorizedAccessException();
}