namespace StackMedicAI.Application.Interfaces.Services;

public interface IBackgroundQueue
{
    ValueTask EnqueueAsync(Guid id, CancellationToken ct = default);
    ValueTask<bool> TryRetryAsync(Guid id, Func<Task<bool>> eligible, CancellationToken ct);
    ValueTask<Guid> DequeueAsync(CancellationToken ct = default);
    void Complete(Guid id);
}
