using StackMedicAI.Application.DTOs;
using StackMedicAI.Shared.Interfaces;
using StackMedicAI.Shared.Services;

namespace StackMedicAI.Services;

public sealed class OfflineSyncService(ApiClient api, DeviceSession session) : IOfflineSyncService
{
    public async Task RefreshAsync(CancellationToken ct)
    {
        bool partial = false;
        session.Progress(true);
        try
        {
            await Fetch<DashboardDto>("api/dashboard/stats");
            await Fetch<List<ProjectDto>>("api/projects");
            await Fetch<List<EndpointDto>>("api/endpoints");
            await Fetch<List<TestResultDto>>("api/tests/history");
            await Fetch<List<DiagnosticDto>>("api/diagnostics");
        }
        finally { session.Progress(false, partial || session.Failed); }

        async Task Fetch<T>(string route)
        {
            ct.ThrowIfCancellationRequested();
            if (session.Offline) return;
            try { await api.GetAsync<T>(route, ct); }
            catch (Exception) when (!ct.IsCancellationRequested) { partial = true; }
        }
    }
}