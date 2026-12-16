using StackMedicAI.Application.DTOs;

namespace StackMedicAI.Application.Interfaces.Repositories;

public interface IDashboardReader
{
    Task<DashboardDto> ReadAsync(Guid? owner, CancellationToken ct);
}