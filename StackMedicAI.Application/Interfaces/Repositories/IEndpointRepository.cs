using StackMedicAI.Domain.Entities; namespace StackMedicAI.Application.Interfaces.Repositories; public interface IEndpointRepository : IRepository<ApiEndpoint> {
    async Task<List<ApiEndpoint>> ForOwnerAsync(Guid owner, Guid? project, IProjectRepository projects, CancellationToken ct)
    {
        var ids = (await projects.ForOwnerAsync(owner, ct)).Select(p => p.Id).ToHashSet();
        return (await ListAsync(ct)).Where(e => ids.Contains(e.ProjectId) && (project == null || e.ProjectId == project)).ToList();
    }

    async Task<List<ApiEndpoint>> MonitoredAsync(CancellationToken ct) =>
        (await ListAsync(ct)).Where(e => e.MonitoringEnabled).ToList();
}
