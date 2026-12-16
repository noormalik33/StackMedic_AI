using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Interfaces.Services;

namespace StackMedicAI.Application.Services;

public sealed class DashboardGeneration
{
    private long version;
    public long Version => Interlocked.Read(ref version);
    public void Invalidate() => Interlocked.Increment(ref version);
}

public class DashboardService(IDashboardReader reader, ICacheService cache, DashboardGeneration generation)
{
    private static readonly SemaphoreSlim[] Gates = Enumerable.Range(0, 128).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public Task<DashboardDto> GetAsync(Guid userId, CancellationToken ct = default) =>
        LoadAsync(userId, false, ct);

    public Task<DashboardDto> GetSystemAsync(Guid adminId, CancellationToken ct = default) =>
        LoadAsync(adminId, true, ct);

    private async Task<DashboardDto> LoadAsync(Guid user, bool system, CancellationToken ct)
    {
        if (user == Guid.Empty) throw new UnauthorizedAccessException();
        var key = system ? $"dashboard:admin:{user}" : $"dashboard:{user}";
        var version = generation.Version;
        if (cache.Get<Entry>(key) is { } hit && hit.Version == version) return hit.Data;
        var gate = Gates[(uint)key.GetHashCode() % Gates.Length];
        await gate.WaitAsync(ct);
        try
        {
            version = generation.Version;
            if (cache.Get<Entry>(key) is { } ready && ready.Version == version) return ready.Data;
            var data = await reader.ReadAsync(system ? null : user, ct);
            if (generation.Version == version)
                cache.Set(key, new Entry(version, data), TimeSpan.FromSeconds(30));
            return data;
        }
        finally { gate.Release(); }
    }

    private sealed record Entry(long Version, DashboardDto Data);
}
