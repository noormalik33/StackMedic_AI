namespace StackMedicAI.Application.DTOs;
public sealed record DiagnosticReportDto(Guid Id, Guid IncidentId, string Status, string Analysis, string SourcesJson,
    DateTime CreatedAt, RunContextDto? Run = null);
