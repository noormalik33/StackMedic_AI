using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StackMedicAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Interfaces.Services;

namespace StackMedicAI.API.Controllers;

[ApiController, Route("api/notifications"), Authorize(Roles = "Developer")]
public class NotificationsController(INotificationRepository notifications, IRealtimeService? realtime = null) : ControllerBase
{
    [HttpGet]
    public async Task<List<NotificationDto>> List(CancellationToken ct) =>
        (await notifications.ForUserAsync(UserId(), ct)).OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id).Select(NotificationDto.From).ToList();

    [HttpGet("page")]
    public async Task<NotificationPage> Page([FromServices] AppDbContext db, CancellationToken ct, int page = 0)
    {
        if (page is < 0 or > 10000000) throw new ArgumentException();
        var owner = UserId();
        var owned = db.Notifications.AsNoTracking().Where(n => n.UserId == owner);
        var rows = await owned.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Skip(page * 10).Take(10)
            .Select(n => new { Item = n, Total = owned.Count(), Unread = owned.Count(m => !m.IsRead) })
            .ToListAsync(ct);
        return new(rows.Select(r => NotificationDto.From(r.Item)).ToList(),
            rows.FirstOrDefault()?.Total ?? 0, rows.FirstOrDefault()?.Unread ?? 0);
    }

    [HttpGet("unread-count")]
    public Task<int> UnreadCount(CancellationToken ct) => notifications.CountUnreadAsync(UserId(), ct);

    [HttpPut("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        var owner = UserId();
        var item = await notifications.GetAsync(id, ct) ?? throw new KeyNotFoundException("Notification not found.");
        if (item.UserId != owner) throw new UnauthorizedAccessException();
        if (!item.IsRead)
        {
            item.IsRead = true;
            await notifications.UpdateAsync(item, ct);
            if (realtime != null) await realtime.WorkspaceChangedAsync(owner, ct);
        }
        return NoContent();
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        var owner = UserId();
        if (await notifications.MarkAllReadAsync(owner, ct) > 0 && realtime != null)
            await realtime.WorkspaceChangedAsync(owner, ct);
        return NoContent();
    }

    private Guid UserId() => Guid.TryParse(User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier),
        out var id) ? id : throw new UnauthorizedAccessException();
}
