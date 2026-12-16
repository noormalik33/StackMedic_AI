namespace StackMedicAI.Application.DTOs;

public sealed record NotificationPage(List<NotificationDto> Items, int Total, int Unread);
