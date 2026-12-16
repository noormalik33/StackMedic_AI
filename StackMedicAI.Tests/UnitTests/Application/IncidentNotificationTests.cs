using StackMedicAI.Application.DTOs;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Domain.Enums;
using StackMedicAI.Infrastructure.BackgroundJobs;

namespace StackMedicAI.Tests.UnitTests.Application;

public class IncidentNotificationTests
{
    [Fact]
    public void AlertReferencesSurviveReadUpdatesWithoutGuessingLegacyLinks()
    {
        var project = new Project { Name = "Inventory", UserId = Guid.NewGuid() };
        var endpoint = new ApiEndpoint { Name = "Search", ProjectId = project.Id };
        var incident = Guid.NewGuid();
        var report = Guid.NewGuid();
        var item = NotificationDto.Create(project, endpoint, incident, NotificationType.DiagnosticReady, "Ready", report);
        item.IsRead = true;
        var dto = NotificationDto.From(item);
        Assert.Equal(project.UserId, item.UserId);
        Assert.Equal(endpoint.Id, dto.EndpointId);
        Assert.Equal(incident, dto.IncidentId);
        Assert.Equal(report, dto.ReportId);
        Assert.Equal("Ready", dto.Message);
        Assert.True(dto.IsRead);
        Assert.Null(NotificationDto.From(new Notification { Message = "API recovered: Search" }).IncidentId);
    }

    [Fact]
    public async Task RetryStaysReservedThroughProcessingAndRejectsStaleAttempts()
    {
        var queue = new BackgroundQueue();
        var id = Guid.NewGuid();
        var results = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => queue.TryRetryAsync(id, () => Task.FromResult(true), default).AsTask()));
        Assert.Single(results, result => result);
        Assert.Equal(id, await queue.DequeueAsync());
        Assert.False(await queue.TryRetryAsync(id, () => Task.FromResult(true), default));
        queue.Complete(id);
        Assert.False(await queue.TryRetryAsync(id, () => Task.FromResult(false), default));
        Assert.True(await queue.TryRetryAsync(id, () => Task.FromResult(true), default));
    }
}
