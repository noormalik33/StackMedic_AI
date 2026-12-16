using Microsoft.EntityFrameworkCore;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Infrastructure.Persistence;

namespace StackMedicAI.Infrastructure.Repositories;

public class ProjectRepository(AppDbContext db) : EfRepository<Project>(db), IProjectRepository
{
    public Task<List<Project>> ForOwnerAsync(Guid owner, CancellationToken ct) =>
        Context.Projects.AsNoTracking().Where(x => x.UserId == owner).ToListAsync(ct);
}
