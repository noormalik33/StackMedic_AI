using Microsoft.EntityFrameworkCore;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Infrastructure.Persistence;

namespace StackMedicAI.Infrastructure.Repositories;

public class NotificationRepository(AppDbContext db, StackMedicAI.Application.Services.DashboardGeneration? generation = null) : EfRepository<Notification>(db), INotificationRepository
{
    public Task<List<Notification>> ForUserAsync(Guid owner, CancellationToken ct) =>
        Context.Notifications.AsNoTracking().Where(n => n.UserId == owner).ToListAsync(ct);

    public Task<int> CountUnreadAsync(Guid owner, CancellationToken ct) =>
        Context.Notifications.CountAsync(n => n.UserId == owner && !n.IsRead, ct);

    public async Task<int> MarkAllReadAsync(Guid owner, CancellationToken ct)
    {
        var count = await Context.Notifications.Where(n => n.UserId == owner && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), ct);
        if (count > 0) generation?.Invalidate();
        return count;
    }
}
