using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Validators;
using StackMedicAI.Domain.Entities;
namespace StackMedicAI.Application.Services;
public class EndpointService(IEndpointRepository endpoints,IProjectRepository projects)
{
    public async Task<List<EndpointDto>> ListAsync(Guid userId,Guid? projectId,CancellationToken ct=default)
    {
        if(projectId.HasValue) await OwnedProjectAsync(userId,projectId.Value,ct);
        return (await endpoints.ForOwnerAsync(userId, projectId, projects, ct)).Select(ToDto).OrderBy(x=>x.Name).ToList();
    }
    public async Task<EndpointDto> CreateAsync(Guid userId,CreateEndpointRequest request,CancellationToken ct=default)
    {
        await OwnedProjectAsync(userId,request.ProjectId,ct); await Validate(request); var e=new ApiEndpoint{ProjectId=request.ProjectId,Name=request.Name.Trim(),Url=request.Url.Trim(),HttpMethod=request.HttpMethod.Trim().ToUpperInvariant(),ExpectedStatusCode=request.ExpectedStatusCode,RequestHeaders=request.RequestHeaders,QueryParameters=request.QueryParameters,RequestBody=request.RequestBody,TimeoutSeconds=Math.Clamp(request.TimeoutSeconds,1,60),ResponseThresholdMs=Math.Clamp(request.ResponseThresholdMs,1,300000),MonitoringEnabled=request.MonitoringEnabled,MonitoringIntervalSeconds=request.MonitoringIntervalSeconds}; await endpoints.AddAsync(e,ct); return ToDto(e);
    }
    public async Task<EndpointDto> UpdateAsync(Guid userId,Guid id,CreateEndpointRequest request,CancellationToken ct=default)
    {
        var e=await OwnedEndpointAsync(userId,id,ct); if(e.ProjectId!=request.ProjectId) throw new UnauthorizedAccessException(); await Validate(request); e.Name=request.Name.Trim(); e.Url=request.Url.Trim(); e.HttpMethod=request.HttpMethod.Trim().ToUpperInvariant(); e.ExpectedStatusCode=request.ExpectedStatusCode; e.RequestHeaders=request.RequestHeaders;e.QueryParameters=request.QueryParameters;e.RequestBody=request.RequestBody;e.TimeoutSeconds=Math.Clamp(request.TimeoutSeconds,1,60);e.ResponseThresholdMs=Math.Clamp(request.ResponseThresholdMs,1,300000);e.MonitoringEnabled=request.MonitoringEnabled;e.MonitoringIntervalSeconds=request.MonitoringIntervalSeconds; await endpoints.UpdateAsync(e,ct); return ToDto(e);
    }
    public async Task DeleteAsync(Guid userId,Guid id,CancellationToken ct=default)=>await endpoints.DeleteAsync(await OwnedEndpointAsync(userId,id,ct),ct);
    public async Task<EndpointDto> ConfigureMonitoringAsync(Guid userId,Guid id,MonitoringConfigRequest request,CancellationToken ct=default){var e=await OwnedEndpointAsync(userId,id,ct);if(request.IntervalSeconds is <30 or >86400)throw new ArgumentException("Monitoring interval must be between 30 and 86400 seconds.");if(request.Enabled&&!string.Equals(e.HttpMethod,"GET",StringComparison.OrdinalIgnoreCase)&&!string.Equals(e.HttpMethod,"HEAD",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Only GET and HEAD endpoints can be monitored.");e.MonitoringEnabled=request.Enabled;e.MonitoringIntervalSeconds=request.IntervalSeconds;if(!request.Enabled)e.LastMonitoredAt=null;await endpoints.UpdateAsync(e,ct);return ToDto(e);}
    private async Task<Project> OwnedProjectAsync(Guid userId,Guid id,CancellationToken ct){var p=await projects.GetAsync(id,ct);if(p is null)throw new KeyNotFoundException("Project not found.");if(p.UserId!=userId)throw new UnauthorizedAccessException();return p;}
    private async Task<ApiEndpoint> OwnedEndpointAsync(Guid userId,Guid id,CancellationToken ct){var e=await endpoints.GetAsync(id,ct);if(e is null)throw new KeyNotFoundException("Endpoint not found.");await OwnedProjectAsync(userId,e.ProjectId,ct);return e;}
    private static async Task Validate(CreateEndpointRequest request)
    {
        if(string.IsNullOrWhiteSpace(request.Name)||request.Name.Trim().Length>160)throw new ArgumentException("Endpoint name is required and must be 160 characters or fewer.");
        if(request.ExpectedStatusCode is <100 or >599)throw new ArgumentException("Expected status must be between 100 and 599.");
        if(request.MonitoringIntervalSeconds is <30 or >86400)throw new ArgumentException("Monitoring interval must be between 30 and 86400 seconds.");
        if(request.MonitoringEnabled && !string.Equals(request.HttpMethod?.Trim(),"GET",StringComparison.OrdinalIgnoreCase) && !string.Equals(request.HttpMethod?.Trim(),"HEAD",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Only GET and HEAD endpoints can be monitored.");
        if((request.RequestHeaders?.Length??0)>8192||(request.QueryParameters?.Length??0)>4096||(request.RequestBody?.Length??0)>65536)throw new ArgumentException("Request metadata or body exceeds the allowed size.");
        if(!EndpointValidator.IsValidMethod(request.HttpMethod))throw new ArgumentException("HTTP method is not supported.");
        if(!await EndpointValidator.IsSafeUrlAsync(request.Url))throw new ArgumentException("Only public HTTPS endpoint URLs are allowed.");
    }
    private static EndpointDto ToDto(ApiEndpoint e)=>new(e.Id,e.ProjectId,e.Name,e.Url,e.HttpMethod,e.ExpectedStatusCode,e.ResponseThresholdMs,e.RequestHeaders,e.QueryParameters,e.RequestBody,e.TimeoutSeconds,e.MonitoringEnabled,e.MonitoringIntervalSeconds,e.LastMonitoredAt);
}
