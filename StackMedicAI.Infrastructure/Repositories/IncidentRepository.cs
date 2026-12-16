using Microsoft.EntityFrameworkCore;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Domain.Enums;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Infrastructure.Persistence;

namespace StackMedicAI.Infrastructure.Repositories;

public class IncidentRepository(AppDbContext db) : EfRepository<Incident>(db), IIncidentRepository
{
    public Task<List<Incident>> ActiveAsync(Guid endpointId, ITestRunRepository runs, CancellationToken ct) =>
        (from incident in Context.Incidents
         join run in Context.ApiTestRuns on incident.TestRunId equals run.Id
         where run.EndpointId == endpointId && incident.Status != IncidentStatus.Resolved
         select incident).ToListAsync(ct);
}
