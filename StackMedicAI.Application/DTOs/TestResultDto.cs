namespace StackMedicAI.Application.DTOs;

public sealed record TestResultDto(
    Guid Id, Guid EndpointId, int? StatusCode, long ResponseTimeMs, bool IsPassed,
    string ResponseSummary, string ErrorCategory = "", string ExecutionStatus = "Completed",
    string? ResponseBody = null, string? ErrorDetails = null, long LatencyMs = 0,
    string? RequestMetadata = null, DateTime? CreatedAt = null,
    RunContextDto? Run = null, Guid? IncidentId = null);
