using StackMedicAI.Application.DTOs;
namespace StackMedicAI.Application.Interfaces.Services;
public interface IRealtimeService
{
    Task WorkspaceChangedAsync(Guid userId, CancellationToken ct = default);
    Task PublishAsync(Guid userId, TestResultDto result, CancellationToken ct = default);
    Task PublishNotificationAsync(Guid userId, NotificationDto notification, CancellationToken ct = default);
}
