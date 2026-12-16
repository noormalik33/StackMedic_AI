using Microsoft.AspNetCore.SignalR.Client;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Shared.Interfaces;

namespace StackMedicAI.Shared.Services;

public sealed class SignalRService(ITokenStorage tokens, HttpClient http, DeviceSession session) : IAsyncDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private HubConnection? connection;
    public bool Disconnected => connection is null || connection.State == HubConnectionState.Disconnected;
    public event Action? Changed;
    public event Action<TestResultDto>? TestCompleted;
    public event Action<NotificationDto>? NotificationReceived;
    public event Action<HubConnectionState>? StateChanged;

    // Live updates are optional. A failed negotiation must not break the page or its REST calls.
    public async Task TryConnectAsync()
    {
        if (session.Offline) return;
        try { await ConnectAsync(session.Lifetime); }
        catch (Exception) { /* ConnectAsync reports the disconnected state. Retry on next visit. */ }
    }

    private async Task ConnectAsync(CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (connection is { State: not HubConnectionState.Disconnected }) return;
            if (connection is not null) await connection.DisposeAsync();
            connection = null;
            var server = session.Network.Backend ?? http.BaseAddress!;
            var account = await tokens.GetAsync();
            if (session.Network.IsDevice && !CustomAuthStateProvider.Read(account).IsInRole("Developer")) return;
            ct.ThrowIfCancellationRequested();
            var next = new HubConnectionBuilder().WithUrl(new Uri(server, "hubs/monitoring"), options =>
            {
                options.AccessTokenProvider = async () => !session.Offline && account == await tokens.GetAsync() ? account : null;
            }).WithAutomaticReconnect().Build();
            next.Reconnecting += _ => { StateChanged?.Invoke(HubConnectionState.Reconnecting); return Task.CompletedTask; };
            next.Reconnected += _ => { if (connection != next || session.Offline) return Task.CompletedTask; session.RequestRefresh(); StateChanged?.Invoke(HubConnectionState.Connected); Changed?.Invoke(); return Task.CompletedTask; };
            next.Closed += _ =>
            {
                // Explicit shutdown detaches the connection and publishes its own final state.
                if (connection == next) StateChanged?.Invoke(HubConnectionState.Disconnected);
                return Task.CompletedTask;
            };
            next.On<TestResultDto>("ApiTestCompleted", result => { if (connection == next && !session.Offline) { TestCompleted?.Invoke(result); session.RequestRefresh(); } });
            next.On<NotificationDto>("NotificationReceived", notification =>
            {
                if (connection != next || session.Offline) return;
                session.RequestRefresh();
                NotificationReceived?.Invoke(notification);
                Changed?.Invoke();
            });
            next.On("WorkspaceChanged", () => { if (connection == next && !session.Offline) { session.RequestRefresh(); Changed?.Invoke(); } });
            connection = next;
            using var negotiation = CancellationTokenSource.CreateLinkedTokenSource(ct);
            negotiation.CancelAfter(TimeSpan.FromSeconds(12));
            await next.StartAsync(negotiation.Token);
            StateChanged?.Invoke(HubConnectionState.Connected);
        }
        catch
        {
            if (connection is not null) await connection.DisposeAsync();
            connection = null;
            StateChanged?.Invoke(HubConnectionState.Disconnected);
            throw;
        }
        finally { gate.Release(); }
    }

    public async Task DisconnectAsync()
    {
        await gate.WaitAsync();
        try
        {
            var previous = connection;
            connection = null;
            if (previous == null) return;
            var notify = previous.State != HubConnectionState.Disconnected;
            await previous.DisposeAsync();
            if (notify) StateChanged?.Invoke(HubConnectionState.Disconnected);
        }
        catch (Exception) { /* Local sign-out and offline access must complete even if transport shutdown fails. */ }
        finally { gate.Release(); }
    }

    public async ValueTask DisposeAsync() { await DisconnectAsync(); gate.Dispose(); }
}
