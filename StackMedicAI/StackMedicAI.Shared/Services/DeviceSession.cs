using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Shared.Interfaces;

namespace StackMedicAI.Shared.Services;

// Scoped to the Blazor view. The platform owns connectivity and encrypted persistence.
public sealed class DeviceSession : IDisposable
{
    private readonly ITokenStorage tokens;
    private readonly IOfflineStorage storage;
    private readonly SemaphoreSlim writer = new(1, 1);
    private readonly object gate = new();
    private CancellationTokenSource lifetime = new();
    private readonly Dictionary<string, DateTimeOffset> stamps = [];
    private readonly Dictionary<string,long> newest = [];
    private bool available;
    public IConnectivityService Network { get; }
    public bool Offline => Network.IsDevice && (!Network.IsOnline || !Network.Active);
    public bool Syncing { get; private set; }
    public bool Failed { get; private set; }
    public DateTimeOffset? CachedAt { get; private set; }
    public DateTimeOffset? LastSync { get; private set; }
    public CancellationToken Lifetime { get { lock (gate) return lifetime.Token; } }
    public event Action? Changed;
    public event Action? ModeChanged;
    public event Action? RefreshRequested;
    public event Action? Rejected;

    public DeviceSession(IConnectivityService network, ITokenStorage tokens, IOfflineStorage storage)
    {
        Network = network;
        this.tokens = tokens;
        this.storage = storage;
        available = !Offline;
        network.Changed += OnNetwork;
    }

    private void OnNetwork()
    {
        if (available != !Offline)
        {
            available = !Offline;
            if (!available) Cancel();
            CachedAt = null;
            ModeChanged?.Invoke();
        }
        Changed?.Invoke();
    }

    private void Cancel()
    {
        CancellationTokenSource previous;
        lock (gate) { previous = lifetime; lifetime = new(); }
        previous.Cancel();
        previous.Dispose();
    }

    public void RequestRefresh() { if (Network.IsDevice && !Offline) RefreshRequested?.Invoke(); }

    public void Progress(bool busy, bool failed = false)
    {
        Syncing = busy;
        Failed = failed;
        Changed?.Invoke();
    }

    private static readonly string[] Routes = ["api/projects", "api/endpoints", "api/tests/history",
        "api/diagnostics", "api/dashboard/stats"];

    public static bool Cacheable(string path) => Routes.Contains(path) ||
        (path.StartsWith("api/diagnostics?incidentId=", StringComparison.Ordinal) &&
        Guid.TryParse(path.Split('=')[1], out _));

    private string Key(string path, string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{Network.Backend}|Developer|{token}|{path}")));

    private sealed record Snapshot(DateTimeOffset Saved, JsonElement Data);
    public DateTimeOffset? Stamp(string path) { lock (gate) return stamps.TryGetValue(path, out var at) ? at : null; }

    public async Task CheckAsync(string? token, CancellationToken ct, bool developer = false)
    {
        ct.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(token) || token != await tokens.GetAsync())
            throw new InvalidOperationException("Session changed. Sign in again.");
        var account = CustomAuthStateProvider.Read(token);
        if (account.Identity?.IsAuthenticated != true || (developer && !account.IsInRole("Developer")))
            throw new InvalidOperationException("An active developer session is required.");
        ct.ThrowIfCancellationRequested();
    }

    public async Task StoreAsync<T>(string path, T value, string token, long started, CancellationToken ct)
    {
        if (!Cacheable(path) || !CustomAuthStateProvider.Read(token).IsInRole("Developer")) return;
        await writer.WaitAsync(ct);
        try
        {
            await CheckAsync(token, ct, true);
            if (newest.GetValueOrDefault(path) > started) return;
            var snapshot = new Snapshot(DateTimeOffset.UtcNow, JsonSerializer.SerializeToElement(value));
            await storage.SaveAsync(Key(path, token), JsonSerializer.Serialize(snapshot));
            lock (gate)
            {
                newest[path] = started;
                stamps[path] = snapshot.Saved;
                if (Routes.All(stamps.ContainsKey)) LastSync = Routes.Min(x => stamps[x]);
            }
        }
        catch (Exception) when (!ct.IsCancellationRequested) { Failed = true; }
        finally { writer.Release(); Changed?.Invoke(); }
    }

    public async Task<T> ReadAsync<T>(string path, string? token, CancellationToken ct)
    {
        await CheckAsync(token, ct, true);
        var source = path switch
        {
            "api/monitoring/health" => "api/endpoints",
            _ when path.StartsWith("api/projects/") => "api/projects",
            _ when path.StartsWith("api/endpoints?projectId=") => "api/endpoints",
            _ => path
        };
        if (!Cacheable(source)) throw new InvalidOperationException("This action requires a connection.");
        Snapshot? snapshot;
        try
        {
            snapshot = await Load(source);
            if (source.StartsWith("api/diagnostics?"))
            {
                var list = await Load("api/diagnostics");
                if (list != null && (snapshot == null || list.Saved > snapshot.Saved))
                {
                    var incident = Guid.Parse(source.Split('=')[1]);
                    var matches = list.Data.Deserialize<List<DiagnosticDto>>()!.Where(x => x.IncidentId == incident).ToList();
                    if (matches.Count > 0 || snapshot == null)
                        snapshot = matches.Count == 0 ? null : new(list.Saved, JsonSerializer.SerializeToElement(matches));
                }
            }
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        { throw new InvalidOperationException("Offline storage unavailable. Reconnect to refresh."); }
        if (snapshot == null) throw new InvalidOperationException("No saved snapshot. Connect to sync this view.");
        var data = snapshot.Data;
        if (path.StartsWith("api/projects/"))
        {
            var project = data.Deserialize<List<ProjectDto>>()!.SingleOrDefault(x => x.Id == Guid.Parse(path.Split('/')[2]));
            if (project == null) throw new InvalidOperationException("Project unavailable offline.");
            data = JsonSerializer.SerializeToElement(project);
        }
        if (path.StartsWith("api/endpoints?projectId="))
        {
            var project = Guid.Parse(path.Split('=')[1]);
            data = JsonSerializer.SerializeToElement(data.Deserialize<List<EndpointDto>>()!.Where(x => x.ProjectId == project));
        }
        var result = data.Deserialize<T>() ?? throw new InvalidOperationException("Invalid snapshot.");
        await CheckAsync(token, ct, true);
        lock (gate)
        {
            stamps[source] = snapshot.Saved;
            if (CachedAt == null || snapshot.Saved < CachedAt) CachedAt = snapshot.Saved;
        }
        Changed?.Invoke();
        return result;

        async Task<Snapshot?> Load(string route)
        {
            var json = await storage.ReadAsync(Key(route, token!));
            return json == null ? null : JsonSerializer.Deserialize<Snapshot>(json);
        }
    }

    public async Task ClearAsync(string? rejected = null)
    {
        await writer.WaitAsync();
        try
        {
            if (rejected != null && rejected != await tokens.GetAsync()) return;
            Cancel();
            lock (gate) { newest.Clear(); stamps.Clear(); LastSync = CachedAt = null; }
            Failed = Syncing = false;
            try { await tokens.ClearAsync(); }
            finally
            {
                try { await storage.ClearAsync(); }
                catch { Failed = true; }
            }
            if (rejected != null) Rejected?.Invoke();
        }
        finally { writer.Release(); Changed?.Invoke(); }
    }

    public void Dispose()
    {
        Network.Changed -= OnNetwork;
        lifetime.Cancel();
        lifetime.Dispose();
    }
}