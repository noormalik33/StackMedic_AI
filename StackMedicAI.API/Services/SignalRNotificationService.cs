using Microsoft.AspNetCore.SignalR;
using StackMedicAI.API.Hubs;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Services;

namespace StackMedicAI.API.Services;

public sealed class SignalRNotificationService(IHubContext<MonitoringHub> hub) : IRealtimeService
{
    public Task WorkspaceChangedAsync(Guid userId, CancellationToken ct = default) =>
        hub.Clients.User(userId.ToString()).SendAsync("WorkspaceChanged", ct);

    public Task PublishAsync(Guid userId, TestResultDto result, CancellationToken ct = default) =>
        hub.Clients.User(userId.ToString()).SendAsync("ApiTestCompleted", result, ct);

    public Task PublishNotificationAsync(Guid userId, NotificationDto notification, CancellationToken ct = default) =>
        hub.Clients.User(userId.ToString()).SendAsync("NotificationReceived", notification, ct);
}
