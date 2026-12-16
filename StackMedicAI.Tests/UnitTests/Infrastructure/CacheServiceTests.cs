using Microsoft.Extensions.Caching.Memory;
using StackMedicAI.Infrastructure.BackgroundJobs;
using StackMedicAI.Infrastructure.Caching;
using Xunit;

namespace StackMedicAI.Tests.UnitTests.Infrastructure;

public sealed class CacheServiceTests
{
    [Fact]
    public void CacheStoresAndRemovesValues()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new MemoryCacheService(cache);

        service.Set("dashboard:user", 42, TimeSpan.FromMinutes(1));

        Assert.Equal(42, service.Get<int>("dashboard:user"));
        service.Remove("dashboard:user");
        Assert.Equal(0, service.Get<int>("dashboard:user"));
    }

    [Fact]
    public void CacheRejectsInvalidLifetime()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new MemoryCacheService(cache);

        Assert.Throws<ArgumentOutOfRangeException>(() => service.Set("key", "value", TimeSpan.Zero));
    }

    [Fact]
    public async Task BackgroundQueuePreservesOrderAndRejectsEmptyJobs()
    {
        var queue = new BackgroundQueue();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        await queue.EnqueueAsync(first);
        await queue.EnqueueAsync(second);

        Assert.Equal(first, await queue.DequeueAsync());
        Assert.Equal(second, await queue.DequeueAsync());
        Assert.Throws<ArgumentException>(() => queue.EnqueueAsync(Guid.Empty));
    }
}