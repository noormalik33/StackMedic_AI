using StackMedicAI.Application.DTOs;

namespace StackMedicAI.Shared.Services;

public class NotificationApiService(ApiClient api)
{
    public event Action? ReadChanged;
    public Task<List<NotificationDto>> ListAsync() => api.GetAsync<List<NotificationDto>>("api/notifications");
    public Task<NotificationPage> PageAsync(int page) => api.GetAsync<NotificationPage>($"api/notifications/page?page={page}");
    public Task<int> UnreadCountAsync() => api.GetAsync<int>("api/notifications/unread-count");
    public Task MarkReadAsync(Guid id) => MarkAsync($"api/notifications/{id}/read");
    public Task MarkAllReadAsync() => MarkAsync("api/notifications/read-all");

    private async Task MarkAsync(string path)
    {
        await api.SendAsync(HttpMethod.Put, path);
        ReadChanged?.Invoke();
    }
}
