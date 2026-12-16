using StackMedicAI.Application.DTOs;

namespace StackMedicAI.Shared.Services;

public class DiagnosticApiService(ApiClient api)
{
    public Task GenerateAsync(Guid incidentId) =>
        api.SendAsync(HttpMethod.Post, $"api/diagnostics/{incidentId}/generate");

    public Task RetryAsync(Guid incidentId, Guid reportId) =>
        api.SendAsync(HttpMethod.Post, $"api/diagnostics/{incidentId}/retry/{reportId}");

    public Task<List<DiagnosticDto>> ListAsync(Guid? incidentId = null) =>
        api.GetAsync<List<DiagnosticDto>>(incidentId.HasValue
            ? $"api/diagnostics?incidentId={incidentId}"
            : "api/diagnostics");
}
