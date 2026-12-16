using StackMedicAI.Application.DTOs;
using StackMedicAI.Shared.Interfaces;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace StackMedicAI.Shared.Services;

public class DashboardApiService(ApiClient api, IOfflineStorage offline, ITokenStorage tokens, DeviceSession session)
{
    private sealed record Snapshot(DateTimeOffset Saved, DashboardDto Data);
    public bool IsOffline { get; private set; }
    public DateTimeOffset? LastSynchronized { get; private set; }

    public async Task<DashboardDto> GetAsync()
    {
        if (session.Network.IsDevice)
        {
            const string route = "api/dashboard/stats";
            var dashboard = await api.GetAsync<DashboardDto>(route);
            IsOffline = session.Offline;
            LastSynchronized = session.Stamp(route);
            return dashboard;
        }
        var token = await tokens.GetAsync();
        if (string.IsNullOrWhiteSpace(token)) throw new InvalidOperationException("Login required");
        var key = "developer-v3-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        Snapshot snapshot;
        try
        {
            var data = await api.GetAsync<DashboardDto>("api/dashboard/stats");
            snapshot = new(DateTimeOffset.UtcNow, data);
            if (token != await tokens.GetAsync()) throw new InvalidOperationException("Session changed");
            await offline.SaveAsync(key, JsonSerializer.Serialize(snapshot));
            IsOffline = false;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            var json = await offline.ReadAsync(key);
            if (json == null) throw;
            snapshot = JsonSerializer.Deserialize<Snapshot>(json) ?? throw new InvalidOperationException();
            IsOffline = true;
        }
        if (token != await tokens.GetAsync()) throw new InvalidOperationException("Session changed");
        LastSynchronized = snapshot.Saved;
        return snapshot.Data;
    }
}