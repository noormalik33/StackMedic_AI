using StackMedicAI.Domain.Entities;

namespace StackMedicAI.Application.Interfaces.Repositories;

public interface INotificationRepository : IRepository<Notification>
{
    async Task<List<Notification>> ForUserAsync(Guid owner, CancellationToken ct) =>
        (await ListAsync(ct)).Where(n => n.UserId == owner).ToList();

    async Task<int> CountUnreadAsync(Guid owner, CancellationToken ct) =>
        (await ForUserAsync(owner, ct)).Count(n => !n.IsRead);

    async Task<int> MarkAllReadAsync(Guid owner, CancellationToken ct)
    {
        var unread = (await ForUserAsync(owner, ct)).Where(n => !n.IsRead).ToList();
        foreach (var n in unread)
        {
            n.IsRead = true;
            await UpdateAsync(n, ct);
        }
        return unread.Count;
    }
}
