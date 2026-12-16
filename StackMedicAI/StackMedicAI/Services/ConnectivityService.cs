using Microsoft.Maui.Networking;
using StackMedicAI.Shared.Interfaces;

namespace StackMedicAI.Services;

public sealed class ConnectivityService : IConnectivityService, IDisposable
{
    private const string Preference = "stackmedic.backend.https";
    private readonly HttpClient probe = new(new HttpClientHandler { AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(6) };
    private readonly object gate = new();
    private CancellationTokenSource? cycle;
    private bool disposed;
    public bool IsDevice => true;
    public bool Active { get; private set; } = true;
    public bool IsOnline { get; private set; }
    public bool Checking { get; private set; }
    public Uri? Backend { get; private set; }
    public event Action? Changed;

    public ConnectivityService()
    {
        var fallback = DeviceInfo.Platform == DevicePlatform.WinUI ? "https://localhost:7048/" :
            DeviceInfo.DeviceType == DeviceType.Virtual ? "https://10.0.2.2:7048/" : "";
        var address = Preferences.Default.Get(Preference, fallback);
        if (!string.IsNullOrEmpty(address)) Backend = Parse(address);
        Connectivity.Current.ConnectivityChanged += NetworkChanged;
        Retry();
    }

    private static Uri Parse(string value)
    {
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var url) ||
            url.Scheme != Uri.UriSchemeHttps || url.UserInfo.Length > 0 ||
            url.Query.Length > 0 || url.Fragment.Length > 0)
            throw new ArgumentException("Enter an HTTPS base URL without credentials, query or fragment.");
        return new Uri(url.AbsoluteUri.TrimEnd('/') + "/");
    }

    public void Configure(string address)
    {
        var url = Parse(address);
        Preferences.Default.Set(Preference, url.AbsoluteUri);
        Backend = url;
        Restart(true);
    }

    public void SetActive(bool active)
    {
        Active = active;
        Restart(true);
    }

    private void NetworkChanged(object? sender, ConnectivityChangedEventArgs e) => Restart(false);
    public void Retry() => Restart(false);
    public void Unreachable() => Restart(true, true);

    private void Restart(bool reset, bool delay = false)
    {
        lock (gate)
        {
            if (disposed) return;
            cycle?.Cancel();
            cycle?.Dispose();
            cycle = new();
            var available = Active && Backend != null &&
                Connectivity.Current.NetworkAccess is not (NetworkAccess.None or NetworkAccess.Unknown);
            if (reset || !available) IsOnline = false;
            Checking = available && !delay;
            Changed?.Invoke();
            if (available) _ = WatchAsync(Backend!, cycle.Token, delay);
        }
    }

    // Network access alone cannot establish reachability of a local or remote API.
    private async Task WatchAsync(Uri backend, CancellationToken ct, bool delay)
    {
        try
        {
            if (delay) await Task.Delay(TimeSpan.FromSeconds(10), ct);
            while (!ct.IsCancellationRequested)
            {
                bool reachable;
                try
                {
                    using var response = await probe.GetAsync(new Uri(backend, "health"), ct);
                    reachable = response.IsSuccessStatusCode &&
                        response.Content.Headers.ContentType?.MediaType == "application/json";
                }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
                { reachable = false; }
                lock (gate)
                {
                    if (ct.IsCancellationRequested) return;
                    var changed = IsOnline != reachable || Checking;
                    IsOnline = reachable;
                    Checking = false;
                    if (changed) Changed?.Invoke();
                }
                await Task.Delay(TimeSpan.FromSeconds(reachable ? 45 : 15), ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    }

    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            Connectivity.Current.ConnectivityChanged -= NetworkChanged;
            cycle?.Cancel();
            cycle?.Dispose();
            probe.Dispose();
        }
    }
}