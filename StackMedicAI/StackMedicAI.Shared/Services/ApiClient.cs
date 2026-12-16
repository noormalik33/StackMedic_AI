using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using StackMedicAI.Shared.Interfaces;

namespace StackMedicAI.Shared.Services;

public class ApiClient(HttpClient http, ITokenStorage tokens, DeviceSession session) : IDisposable
{
    // Scoped to a single Web circuit. Never share device, mutation or completed requests.
    private readonly object gate = new();
    private readonly Dictionary<(string,Type), Task> reads = [];
    private CancellationTokenSource page = new();

    public void LeavePage()
    {
        if (session.Network.IsDevice) return;
        CancellationTokenSource old;
        lock (gate) { old = page; page = new(); reads.Clear(); }
        old.Cancel();
        old.Dispose();
    }

    public void Dispose() { page.Cancel(); page.Dispose(); }

    public Task<T> GetAsync<T>(string path, CancellationToken ct = default)
    {
        if (session.Network.IsDevice || ct.CanBeCanceled || path == "api/notifications/unread-count")
            return SendAsync<T>(HttpMethod.Get, path, null, ct);
        lock (gate)
        {
            var key = (path, typeof(T));
            if (reads.TryGetValue(key, out var active) && !active.IsCompleted) return (Task<T>)active;
            var request = SendAsync<T>(HttpMethod.Get, path, null, page.Token);
            reads[key] = request;
            return ReleaseAsync(request, key);
        }
    }

    private async Task<T> ReleaseAsync<T>(Task<T> request, (string, Type) key)
    {
        try { return await request; }
        finally
        {
            lock (gate)
                if (reads.GetValueOrDefault(key) == request) reads.Remove(key);
        }
    }
    public Task<T> PostAsync<T>(string path, object body) => SendAsync<T>(HttpMethod.Post, path, body);
    public Task<T> PutAsync<T>(string path, object body) => SendAsync<T>(HttpMethod.Put, path, body);
    public Task DeleteAsync(string path) => SendAsync(HttpMethod.Delete, path);
    public Task SendAsync(HttpMethod method, string path, object? body = null) =>
        SendAsync<NoContent>(method, path, body);
    private sealed class NoContent { }

    public async Task<T> SendAsync<T>(HttpMethod method, string path, object? body = null, CancellationToken ct = default)
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var device = session.Network.IsDevice;
        var anonymous = path is "api/auth/login" or "api/auth/register";
        var backend = session.Network.Backend;
        using var scope = CancellationTokenSource.CreateLinkedTokenSource(ct, session.Lifetime);
        var cancellation = scope.Token;
        var token = anonymous ? null : await tokens.GetAsync();
        if (session.Offline)
        {
            if (method != HttpMethod.Get) throw new InvalidOperationException("Offline mode is read-only.");
            return await session.ReadAsync<T>(path, token, cancellation);
        }
        if (device && !anonymous) await session.CheckAsync(token, cancellation);
        using var req = new HttpRequestMessage(method, device ? new Uri(backend!, path) : new Uri(path, UriKind.Relative));
        if (!string.IsNullOrWhiteSpace(token)) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body != null) req.Content = JsonContent.Create(body);
        try
        {
            using var res = await http.SendAsync(req, cancellation);
            if (device && backend != session.Network.Backend) throw new InvalidOperationException("Server changed.");
            if (!res.IsSuccessStatusCode)
            {
                if (device && token != null && res.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    await session.ClearAsync(token);
                    throw new InvalidOperationException("Access changed. Sign in again.");
                }
                if (device && res.StatusCode is HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout)
                    throw new HttpRequestException("API temporarily unavailable.");
                var detail = device || typeof(T) == typeof(NoContent) ? "" : await res.Content.ReadAsStringAsync(cancellation);
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(detail) ? $"API returned {(int)res.StatusCode}" : detail);
            }
            if (method != HttpMethod.Get) lock (gate) reads.Clear();
            var value = typeof(T) == typeof(NoContent) ? (T)(object)new NoContent() :
                await res.Content.ReadFromJsonAsync<T>(cancellation) ?? throw new InvalidOperationException("Empty response");
            if (device && !anonymous)
            {
                if (method == HttpMethod.Get) await session.StoreAsync(path, value, token!, started, cancellation);
                else if (path != "api/ai/generate-tests") session.RequestRefresh();
                await session.CheckAsync(token, cancellation);
            }
            cancellation.ThrowIfCancellationRequested();
            return value;
        }
        catch (Exception ex) when (device && !cancellation.IsCancellationRequested &&
            ex is HttpRequestException or TaskCanceledException)
        {
            session.Network.Unreachable();
            throw new InvalidOperationException(method == HttpMethod.Get
                ? "Server unavailable. Open the saved view offline."
                : "Connection interrupted. Verify the result before retrying.");
        }
    }
}
