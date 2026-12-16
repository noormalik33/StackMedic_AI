using StackMedicAI.Application.DTOs;
namespace StackMedicAI.Shared.Services;
public class ProjectApiService(ApiClient api)
{
    public Task<List<ProjectDto>> ListAsync()=>api.GetAsync<List<ProjectDto>>("api/projects");
    public Task<ProjectDto> GetAsync(Guid id)=>api.GetAsync<ProjectDto>($"api/projects/{id}");
    public Task<ProjectDto> CreateAsync(CreateProjectRequest input)=>api.PostAsync<ProjectDto>("api/projects",input);
    public Task<ProjectDto> UpdateAsync(Guid id,CreateProjectRequest input)=>api.PutAsync<ProjectDto>($"api/projects/{id}",input);
    public Task DeleteAsync(Guid id)=>api.DeleteAsync($"api/projects/{id}");
}
