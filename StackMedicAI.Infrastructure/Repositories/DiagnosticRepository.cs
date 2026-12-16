using Microsoft.EntityFrameworkCore;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Infrastructure.Persistence;
namespace StackMedicAI.Infrastructure.Repositories;

public class DiagnosticRepository(AppDbContext db) : EfRepository<DiagnosticReport>(db), IDiagnosticRepository
{
    public Task<DiagnosticReport?> LatestAsync(Guid incidentId, CancellationToken ct) =>
        Context.DiagnosticReports.AsNoTracking().Where(x => x.IncidentId == incidentId)
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).FirstOrDefaultAsync(ct);
}
