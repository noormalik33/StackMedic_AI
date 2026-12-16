namespace StackMedicAI.Application.DTOs;

public sealed record DiagnosticDto(
    Guid? Id, Guid IncidentId, string Status, string? Analysis, string? SourcesJson,
    DateTime? CreatedAt = null, RunContextDto? Run = null,
    string? IncidentSummary = null, DateTime? IncidentCreatedAt = null);
