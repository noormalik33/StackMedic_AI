using StackMedicAI.Domain.Entities; namespace StackMedicAI.Application.Interfaces.Repositories; public interface IProjectRepository : IRepository<Project> {
    async Task<List<Project>> ForOwnerAsync(Guid owner, CancellationToken ct) =>
        (await ListAsync(ct)).Where(x => x.UserId == owner).ToList();
}
