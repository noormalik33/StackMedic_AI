using System.Collections.Concurrent;
using System.Threading.Channels;
using StackMedicAI.Application.Interfaces.Services;

namespace StackMedicAI.Infrastructure.BackgroundJobs;

public class BackgroundQueue : IBackgroundQueue
{
    private readonly Channel<Guid> jobs = Channel.CreateBounded<Guid>(new BoundedChannelOptions(100)
        { FullMode = BoundedChannelFullMode.Wait, SingleReader = true });
    private readonly ConcurrentDictionary<Guid, byte> active = new();

    public ValueTask EnqueueAsync(Guid id, CancellationToken ct = default)
    {
        if (id == Guid.Empty) throw new ArgumentException("A background job id is required.", nameof(id));
        return new ValueTask(TryRetryAsync(id, () => Task.FromResult(true), ct).AsTask());
    }

    public async ValueTask<bool> TryRetryAsync(Guid id, Func<Task<bool>> eligible, CancellationToken ct)
    {
        // Reserve before checking the latest attempt. Keep the reservation through worker completion.
        if (id == Guid.Empty || !active.TryAdd(id, 0)) return false;
        var queued = false;
        try
        {
            if (!await eligible()) return false;
            ct.ThrowIfCancellationRequested();
            if (!jobs.Writer.TryWrite(id)) return false;
            queued = true;
            return true;
        }
        finally { if (!queued) Complete(id); }
    }

    public ValueTask<Guid> DequeueAsync(CancellationToken ct = default) => jobs.Reader.ReadAsync(ct);
    public void Complete(Guid id) => active.TryRemove(id, out _);
}
