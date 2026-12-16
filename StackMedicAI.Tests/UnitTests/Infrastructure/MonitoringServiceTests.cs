using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Infrastructure.Monitoring;

namespace StackMedicAI.Tests.UnitTests.Infrastructure;

public sealed class MonitoringServiceTests
{
    [Fact]
    public async Task DisabledEndpointIsNotChecked()
    {
        var tester = new FakeApiTestingService();
        var service = new MonitoringService(tester);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CheckAsync(new ApiEndpoint { MonitoringEnabled = false }));
        Assert.Equal(0, tester.Calls);
    }

    [Fact]
    public async Task NonGetOrHeadEndpointIsRejected()
    {
        var tester = new FakeApiTestingService();
        var service = new MonitoringService(tester);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CheckAsync(new ApiEndpoint { MonitoringEnabled = true, HttpMethod = "POST" }));
        Assert.Equal(0, tester.Calls);
    }

    [Fact]
    public async Task EnabledGetDelegatesAndPreservesCancellation()
    {
        var tester = new FakeApiTestingService();
        var service = new MonitoringService(tester);
        using var cancellation = new CancellationTokenSource();
        var endpoint = new ApiEndpoint { MonitoringEnabled = true, HttpMethod = "GET" };

        var result = await service.CheckAsync(endpoint, cancellation.Token);

        Assert.Same(tester.Result, result);
        Assert.StartsWith("StackMedicAI/1 Automatic ", result.RequestMetadata);
        Assert.Equal(1, tester.Calls);
        Assert.Equal(cancellation.Token, tester.Token);
    }

    private sealed class FakeApiTestingService : IApiTestingService
    {
        public ApiTestRun Result { get; } = new() { IsPassed = true };
        public int Calls { get; private set; }
        public CancellationToken Token { get; private set; }

        public Task<ApiTestRun> RunAsync(ApiEndpoint endpoint, CancellationToken ct = default)
        {
            Calls++;
            Token = ct;
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(Result);
        }
    }
}
