using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using StackMedicAI.API.Controllers;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Domain.Entities;

namespace StackMedicAI.Tests.UnitTests.API;

public sealed class NotificationsControllerTests
{
    [Fact]
    public async Task ListAndUnreadCountAreLimitedToTheAuthenticatedUser()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var repository = new NotificationRepository(new List<Notification>
        {
            new() { UserId = owner, Message = "private", IsRead = false },
            new() { UserId = other, Message = "other", IsRead = false }
        });
        var controller = Controller(repository, owner);

        var result = await controller.List(CancellationToken.None);
        var count = await controller.UnreadCount(CancellationToken.None);

        Assert.Single(result);
        Assert.Equal("private", result[0].Message);
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task MarkReadRejectsNotificationsOwnedByAnotherUser()
    {
        var owner = Guid.NewGuid();
        var notification = new Notification { UserId = Guid.NewGuid(), Message = "private" };
        var controller = Controller(new NotificationRepository(new List<Notification> { notification }), owner);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => controller.MarkRead(notification.Id, CancellationToken.None));
    }

    [Fact]
    public async Task MarkReadAndMarkAllReadUpdateOnlyOwnedNotifications()
    {
        var owner = Guid.NewGuid();
        var own = new Notification { UserId = owner, Message = "one" };
        var ownTwo = new Notification { UserId = owner, Message = "two" };
        var other = new Notification { UserId = Guid.NewGuid(), Message = "other" };
        var repository = new NotificationRepository(new List<Notification> { own, ownTwo, other });
        var controller = Controller(repository, owner);

        await controller.MarkRead(own.Id, CancellationToken.None);
        await controller.MarkAllRead(CancellationToken.None);

        Assert.True(own.IsRead);
        Assert.True(ownTwo.IsRead);
        Assert.False(other.IsRead);
    }

    private static NotificationsController Controller(INotificationRepository repository, Guid userId)
    {
        var controller = new NotificationsController(repository) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", userId.ToString()), new Claim(ClaimTypes.Role, "Developer") }, "test"));
        return controller;
    }

    private sealed class NotificationRepository(List<Notification> items) : INotificationRepository
    {
        public Task<Notification?> GetAsync(Guid id, CancellationToken ct = default) => Task.FromResult(items.SingleOrDefault(x => x.Id == id));
        public Task<List<Notification>> ListAsync(CancellationToken ct = default) => Task.FromResult(items.ToList());
        public Task AddAsync(Notification entity, CancellationToken ct = default) { items.Add(entity); return Task.CompletedTask; }
        public Task UpdateAsync(Notification entity, CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteAsync(Notification entity, CancellationToken ct = default) { items.Remove(entity); return Task.CompletedTask; }
    }
}
