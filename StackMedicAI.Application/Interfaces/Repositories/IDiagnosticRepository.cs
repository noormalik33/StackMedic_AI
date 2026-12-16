using StackMedicAI.Domain.Entities;
namespace StackMedicAI.Application.Interfaces.Repositories;
public interface IDiagnosticRepository : IRepository<DiagnosticReport>
{
    Task<DiagnosticReport?> LatestAsync(Guid incidentId, CancellationToken ct);
}
