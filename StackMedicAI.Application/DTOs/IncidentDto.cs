namespace StackMedicAI.Application.DTOs;

public sealed record IncidentDto(Guid Id, Guid EndpointId, Guid TestRunId, string Summary,
    string Severity, string Status, DateTime CreatedAt, RunContextDto? Run = null,
    string? ErrorType = null, DateTime? RecoveredAt = null, Guid? ProjectId = null,
    Guid? ReportId = null, string? ReportStatus = null);
