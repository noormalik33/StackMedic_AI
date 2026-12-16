using Microsoft.EntityFrameworkCore;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Infrastructure.Persistence;

namespace StackMedicAI.Infrastructure.Repositories;

public class EndpointRepository(AppDbContext db) : EfRepository<ApiEndpoint>(db), IEndpointRepository
{
    public Task<List<ApiEndpoint>> ForOwnerAsync(Guid owner, Guid? project, IProjectRepository projects, CancellationToken ct) =>
        (from e in Context.ApiEndpoints.AsNoTracking()
         join p in Context.Projects on e.ProjectId equals p.Id
         where p.UserId == owner && (project == null || e.ProjectId == project)
         select e).ToListAsync(ct);

    public Task<List<ApiEndpoint>> MonitoredAsync(CancellationToken ct) =>
        Context.ApiEndpoints.AsNoTracking().Where(e => e.MonitoringEnabled &&
            (e.HttpMethod.ToUpper() == "GET" || e.HttpMethod.ToUpper() == "HEAD")).ToListAsync(ct);
}
