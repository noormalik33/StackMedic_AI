namespace StackMedicAI.Shared.Interfaces;

public interface IConnectivityService
{
    bool IsOnline { get; }
    bool IsDevice => false;
    bool Active => true;
    Uri? Backend => null;
    bool Checking => false;
    event Action? Changed { add { } remove { } }
    void Configure(string address) => throw new NotSupportedException();
    void Retry() { }
    void Unreachable() { }
}

public interface IOfflineSyncService
{
    Task RefreshAsync(CancellationToken ct);
}