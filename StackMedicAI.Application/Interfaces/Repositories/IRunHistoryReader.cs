using StackMedicAI.Application.DTOs;

namespace StackMedicAI.Application.Interfaces.Repositories;

public interface IRunHistoryReader
{
    Task<List<IncidentDto>> IncidentsAsync(Guid userId, Guid? id, CancellationToken ct);
    Task<List<TestResultDto>> HistoryAsync(Guid userId, CancellationToken ct);
    Task<List<DiagnosticDto>> DiagnosticsAsync(Guid userId, Guid? incidentId, CancellationToken ct);
}
