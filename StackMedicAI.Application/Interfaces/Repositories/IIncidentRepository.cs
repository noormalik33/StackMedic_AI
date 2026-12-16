using StackMedicAI.Domain.Entities; namespace StackMedicAI.Application.Interfaces.Repositories; public interface IIncidentRepository : IRepository<Incident> {
    async Task<List<Incident>> ActiveAsync(Guid endpointId, ITestRunRepository runs, CancellationToken ct)
    {
        var ids = (await runs.ListAsync(ct)).Where(x => x.EndpointId == endpointId).Select(x => x.Id).ToHashSet();
        return (await ListAsync(ct)).Where(x => x.Status != StackMedicAI.Domain.Enums.IncidentStatus.Resolved &&
            ids.Contains(x.TestRunId)).ToList();
    }
}
