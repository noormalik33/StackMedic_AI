using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Services;
using StackMedicAI.Domain.Entities;
using StackMedicAI.Domain.Enums;

namespace StackMedicAI.Tests.UnitTests.Application;

public sealed class IncidentServiceTests
{
    [Fact]
    public async Task InvestigatingIncidentRemainsActiveUntilOneRecovery()
    {
        var fixture = new Fixture();
        var failed = new ApiTestRun { EndpointId = fixture.Endpoint.Id };
        await fixture.Runs.AddAsync(failed);
        var incident = await fixture.Service.CreateForFailedRunAsync(failed);
        await fixture.Service.InvestigateAsync(fixture.Owner, incident!.Id, default);
        Assert.Equal(IncidentStatus.Investigating, incident.Status);
        Assert.Null(await fixture.Service.CreateForFailedRunAsync(failed));
        Assert.Equal(1, await fixture.Service.RecoverAsync(new ApiTestRun { EndpointId = failed.EndpointId, IsPassed = true }));
        var recovery = Assert.Single(fixture.Notifications.Items, x => x.Type == NotificationType.Recovery);
        Assert.Equal(incident.Id, StackMedicAI.Application.DTOs.NotificationDto.From(recovery).IncidentId);
    }

    [Fact]
    public async Task FailedRunCreatesOnlyOneActiveIncidentAndUsesSeverity()
    {
        var fixture = new Fixture();
        var first = new ApiTestRun { EndpointId = fixture.Endpoint.Id, IsPassed = false, StatusCode = 503, ResponseSummary = "service unavailable", ErrorCategory = "Http" };
        var second = new ApiTestRun { EndpointId = fixture.Endpoint.Id, IsPassed = false, StatusCode = 503, ResponseSummary = "service unavailable", ErrorCategory = "Http" };
        await fixture.Runs.AddAsync(first);
        await fixture.Runs.AddAsync(second);

        var created = await fixture.Service.CreateForFailedRunAsync(first);
        var duplicate = await fixture.Service.CreateForFailedRunAsync(second);

        Assert.NotNull(created);
        Assert.Null(duplicate);
        Assert.Single(fixture.Incidents.Items);
        Assert.Equal("Critical: service unavailable", fixture.Incidents.Items[0].Summary);
        Assert.Single(fixture.Notifications.Items);
    }

    [Fact]
    public async Task PassingRunResolvesActiveIncidentOnlyOnce()
    {
        var fixture = new Fixture();
        var failed = new ApiTestRun { EndpointId = fixture.Endpoint.Id, IsPassed = false, ResponseSummary = "timeout", ErrorCategory = "Timeout" };
        await fixture.Runs.AddAsync(failed);
        await fixture.Service.CreateForFailedRunAsync(failed);
        var passing = new ApiTestRun { EndpointId = fixture.Endpoint.Id, IsPassed = true, ResponseSummary = "OK" };
        await fixture.Runs.AddAsync(passing);

        Assert.Equal(1, await fixture.Service.RecoverAsync(passing));
        Assert.Equal(0, await fixture.Service.RecoverAsync(passing));
        Assert.Equal(IncidentStatus.Resolved, fixture.Incidents.Items.Single().Status);
        Assert.Single(fixture.Notifications.Items, x => x.Type == NotificationType.Recovery);
    }

    [Fact]
    public async Task ManualResolutionRequiresPassingRetestAndPreservesOwnership()
    {
        var fixture = new Fixture();
        var failed = new ApiTestRun { EndpointId = fixture.Endpoint.Id, IsPassed = false, ResponseSummary = "bad gateway", StatusCode = 502 };
        await fixture.Runs.AddAsync(failed);
        var incident = await fixture.Service.CreateForFailedRunAsync(failed);
        Assert.NotNull(incident);

        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Service.ResolveAsync(fixture.Owner, incident!.Id, false));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.Service.ResolveAsync(Guid.NewGuid(), incident.Id, true));
        await fixture.Service.ResolveAsync(fixture.Owner, incident.Id, true);

        Assert.Equal(IncidentStatus.Resolved, fixture.Incidents.Items.Single().Status);
    }

    private sealed class Fixture
    {
        public Guid Owner { get; } = Guid.NewGuid();
        public Project Project { get; }
        public ApiEndpoint Endpoint { get; }
        public MemoryRepository<Incident> Incidents { get; } = new();
        public MemoryRepository<ApiTestRun> Runs { get; } = new();
        public MemoryRepository<Notification> Notifications { get; } = new();
        public IncidentService Service { get; }

        public Fixture()
        {
            Project = new Project { UserId = Owner, Name = "Project" };
            Endpoint = new ApiEndpoint { ProjectId = Project.Id, Name = "Health", Url = "https://example.com" };
            Service = new IncidentService(new IncidentRepo(Incidents), new ProjectRepo(Project), new EndpointRepo(Endpoint), new RunRepo(Runs), new NotificationRepo(Notifications));
        }
    }

    private sealed class MemoryRepository<T> where T : class
    {
        public List<T> Items { get; } = [];
        public Task<T?> GetAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Items.SingleOrDefault(x => (Guid)x.GetType().GetProperty("Id")!.GetValue(x)! == id));
        public Task<List<T>> ListAsync(CancellationToken ct = default) => Task.FromResult(Items.ToList());
        public Task AddAsync(T entity, CancellationToken ct = default) { Items.Add(entity); return Task.CompletedTask; }
        public Task UpdateAsync(T entity, CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteAsync(T entity, CancellationToken ct = default) { Items.Remove(entity); return Task.CompletedTask; }
    }

    private sealed class IncidentRepo(MemoryRepository<Incident> store) : IIncidentRepository
    { public Task<Incident?> GetAsync(Guid id, CancellationToken ct = default) => store.GetAsync(id, ct); public Task<List<Incident>> ListAsync(CancellationToken ct = default) => store.ListAsync(ct); public Task AddAsync(Incident e, CancellationToken ct = default) => store.AddAsync(e, ct); public Task UpdateAsync(Incident e, CancellationToken ct = default) => store.UpdateAsync(e, ct); public Task DeleteAsync(Incident e, CancellationToken ct = default) => store.DeleteAsync(e, ct); }
    private sealed class ProjectRepo(Project project) : IProjectRepository
    { public Task<Project?> GetAsync(Guid id, CancellationToken ct = default) => Task.FromResult<Project?>(id == project.Id ? project : null); public Task<List<Project>> ListAsync(CancellationToken ct = default) => Task.FromResult(new List<Project> { project }); public Task AddAsync(Project e, CancellationToken ct = default) => Task.CompletedTask; public Task UpdateAsync(Project e, CancellationToken ct = default) => Task.CompletedTask; public Task DeleteAsync(Project e, CancellationToken ct = default) => Task.CompletedTask; }
    private sealed class EndpointRepo(ApiEndpoint endpoint) : IEndpointRepository
    { public Task<ApiEndpoint?> GetAsync(Guid id, CancellationToken ct = default) => Task.FromResult<ApiEndpoint?>(id == endpoint.Id ? endpoint : null); public Task<List<ApiEndpoint>> ListAsync(CancellationToken ct = default) => Task.FromResult(new List<ApiEndpoint> { endpoint }); public Task AddAsync(ApiEndpoint e, CancellationToken ct = default) => Task.CompletedTask; public Task UpdateAsync(ApiEndpoint e, CancellationToken ct = default) => Task.CompletedTask; public Task DeleteAsync(ApiEndpoint e, CancellationToken ct = default) => Task.CompletedTask; }
    private sealed class RunRepo(MemoryRepository<ApiTestRun> store) : ITestRunRepository
    { public Task<ApiTestRun?> GetAsync(Guid id, CancellationToken ct = default) => store.GetAsync(id, ct); public Task<List<ApiTestRun>> ListAsync(CancellationToken ct = default) => store.ListAsync(ct); public Task AddAsync(ApiTestRun e, CancellationToken ct = default) => store.AddAsync(e, ct); public Task UpdateAsync(ApiTestRun e, CancellationToken ct = default) => store.UpdateAsync(e, ct); public Task DeleteAsync(ApiTestRun e, CancellationToken ct = default) => store.DeleteAsync(e, ct); }
    private sealed class NotificationRepo(MemoryRepository<Notification> store) : INotificationRepository
    { public Task<Notification?> GetAsync(Guid id, CancellationToken ct = default) => store.GetAsync(id, ct); public Task<List<Notification>> ListAsync(CancellationToken ct = default) => store.ListAsync(ct); public Task AddAsync(Notification e, CancellationToken ct = default) => store.AddAsync(e, ct); public Task UpdateAsync(Notification e, CancellationToken ct = default) => store.UpdateAsync(e, ct); public Task DeleteAsync(Notification e, CancellationToken ct = default) => store.DeleteAsync(e, ct); }
}
