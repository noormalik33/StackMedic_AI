namespace StackMedicAI.Application.DTOs;

public sealed record RunContextDto(
    Guid TestRunId, Guid EndpointId, string ProjectName, string EndpointName,
    string? HttpMethod, string? ApiUrl, string Source, bool UsesCurrentEndpoint,
    DateTime CreatedAt, int? StatusCode, long ResponseTimeMs);
