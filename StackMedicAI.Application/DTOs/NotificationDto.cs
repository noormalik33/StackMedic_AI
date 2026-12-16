using System.Text.Json;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Domain.Enums;

namespace StackMedicAI.Application.DTOs;

public sealed record NotificationDto(Guid Id, string Message, bool IsRead, DateTime? CreatedAt = null,
    string Type = "", Guid? IncidentId = null, Guid? EndpointId = null, string? EndpointName = null,
    string? ProjectName = null, Guid? ReportId = null)
{
    private const string Prefix = "StackMedicAI/1 ";
    private sealed record Event(Guid IncidentId, Guid EndpointId, string Endpoint, string Project, string Text, Guid? ReportId);

    public static Notification Create(Project project, ApiEndpoint endpoint, Guid incidentId,
        NotificationType type, string message, Guid? reportId = null) => new()
    {
        UserId = project.UserId, Type = type,
        Message = Prefix + JsonSerializer.Serialize(new Event(incidentId, endpoint.Id, endpoint.Name, project.Name, message, reportId))
    };

    public static NotificationDto From(Notification n)
    {
        var dto = new NotificationDto(n.Id, n.Message, n.IsRead, n.CreatedAt, n.Type.ToString());
        if (n.Message?.StartsWith(Prefix, StringComparison.Ordinal) != true) return dto;
        try
        {
            var data = JsonSerializer.Deserialize<Event>(n.Message[Prefix.Length..]);
            if (data != null && data.IncidentId != Guid.Empty && data.EndpointId != Guid.Empty)
                return dto with { Message = data.Text, IncidentId = data.IncidentId, EndpointId = data.EndpointId,
                    EndpointName = data.Endpoint, ProjectName = data.Project, ReportId = data.ReportId };
        }
        catch (JsonException) { }
        return dto with { Message = "Notification details unavailable." };
    }
}
