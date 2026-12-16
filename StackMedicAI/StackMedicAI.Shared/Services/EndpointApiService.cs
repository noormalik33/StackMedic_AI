using StackMedicAI.Application.DTOs;
namespace StackMedicAI.Shared.Services;
public class EndpointApiService(ApiClient api)
{
    public Task<List<EndpointDto>> ListAsync(Guid? projectId=null)=>api.GetAsync<List<EndpointDto>>(projectId.HasValue?$"api/endpoints?projectId={projectId}":"api/endpoints");
    public Task<EndpointDto> CreateAsync(CreateEndpointRequest input)=>api.PostAsync<EndpointDto>("api/endpoints",input);
    public Task<EndpointDto> UpdateAsync(Guid id,CreateEndpointRequest input)=>api.PutAsync<EndpointDto>($"api/endpoints/{id}",input);
    public Task DeleteAsync(Guid id)=>api.DeleteAsync($"api/endpoints/{id}");
}
