using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Validators;
using StackMedicAI.Domain.Entities;
namespace StackMedicAI.Application.Services;
public class ProjectService(IProjectRepository repo)
{
    public async Task<List<ProjectDto>> ListAsync(Guid userId,CancellationToken ct=default)=>(await repo.ForOwnerAsync(userId,ct)).OrderByDescending(x=>x.CreatedAt).Select(ToDto).ToList();
    public async Task<ProjectDto> GetAsync(Guid userId,Guid id,CancellationToken ct=default)=>ToDto(await OwnedAsync(userId,id,ct));
    public async Task<ProjectDto> CreateAsync(Guid userId,CreateProjectRequest request,CancellationToken ct=default)
    {
        Validate(request.Name);
        var p=new Project{UserId=userId,Name=request.Name.Trim(),Description=(request.Description??string.Empty).Trim()};
        await repo.AddAsync(p,ct); return ToDto(p);
    }
    public async Task<ProjectDto> UpdateAsync(Guid userId,Guid id,CreateProjectRequest request,CancellationToken ct=default)
    {
        Validate(request.Name); var p=await OwnedAsync(userId,id,ct); p.Name=request.Name.Trim(); p.Description=(request.Description??string.Empty).Trim(); await repo.UpdateAsync(p,ct); return ToDto(p);
    }
    public async Task DeleteAsync(Guid userId,Guid id,CancellationToken ct=default)=>await repo.DeleteAsync(await OwnedAsync(userId,id,ct),ct);
    private async Task<Project> OwnedAsync(Guid userId,Guid id,CancellationToken ct){var p=await repo.GetAsync(id,ct); if(p is null) throw new KeyNotFoundException("Project not found."); if(p.UserId!=userId) throw new UnauthorizedAccessException(); return p;}
    private static void Validate(string? name){if(!ProjectValidator.IsValid(name)) throw new ArgumentException("Project name is required and must be 120 characters or fewer.");}
    private static ProjectDto ToDto(Project p)=>new(p.Id,p.Name,p.Description);
}
