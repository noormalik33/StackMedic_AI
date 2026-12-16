namespace StackMedicAI.Application.DTOs;
public sealed record CreateEndpointRequest(Guid ProjectId, string Name, string Url, string HttpMethod, int ExpectedStatusCode, string? RequestHeaders = null, string? QueryParameters = null, string? RequestBody = null, int TimeoutSeconds = 10, int ResponseThresholdMs = 1000, bool MonitoringEnabled = false, int MonitoringIntervalSeconds = 60);
