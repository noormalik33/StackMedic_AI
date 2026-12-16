using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Services;
using StackMedicAI.Domain.Entities;
using Xunit;

namespace StackMedicAI.Tests.UnitTests.Application
{
    public class ProjectServiceTests
    {
        [Fact]
        public async Task ProjectCrudAndOwnershipAreEnforced()
        {
            var owner = Guid.NewGuid();
            var other = Guid.NewGuid();
            var repo = new ProjectRepositoryFake();
            var service = new ProjectService(repo);
            var created = await service.CreateAsync(owner, new CreateProjectRequest("Owned project", "initial"));
            Assert.Single(await service.ListAsync(owner));
            Assert.Empty(await service.ListAsync(other));
            var updated = await service.UpdateAsync(owner, created.Id, new CreateProjectRequest("Renamed", "updated"));
            Assert.Equal("Renamed", updated.Name);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetAsync(other, created.Id));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.DeleteAsync(other, created.Id));
            await service.DeleteAsync(owner, created.Id);
            Assert.Empty(await service.ListAsync(owner));
        }

        [Fact]
        public async Task EndpointCrudOwnershipAndValidationAreEnforced()
        {
            var owner = Guid.NewGuid();
            var other = Guid.NewGuid();
            var projectRepo = new ProjectRepositoryFake();
            var endpointRepo = new EndpointRepositoryFake();
            var project = new Project { UserId = owner, Name = "Project" };
            await projectRepo.AddAsync(project);
            var service = new EndpointService(endpointRepo, projectRepo);
            var created = await service.CreateAsync(owner, new CreateEndpointRequest(project.Id, "Health", "https://httpbin.org/status/200", "GET", 200));
            Assert.Single(await service.ListAsync(owner, project.Id));
            Assert.Empty(await service.ListAsync(other, null));
            var updated = await service.UpdateAsync(owner, created.Id, new CreateEndpointRequest(project.Id, "Updated", "https://httpbin.org/status/200", "POST", 200));
            Assert.Equal("POST", updated.HttpMethod);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateAsync(other, created.Id, new CreateEndpointRequest(project.Id, "No", "https://httpbin.org/status/200", "GET", 200)));
            await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(owner, new CreateEndpointRequest(project.Id, "Private", "https://127.0.0.1/", "GET", 200)));
            await service.DeleteAsync(owner, created.Id);
            Assert.Empty(await service.ListAsync(owner, project.Id));
        }

        private sealed class ProjectRepositoryFake : IProjectRepository
        {
            private readonly List<Project> items = new List<Project>();

            public Task<Project?> GetAsync(Guid id, CancellationToken ct = default) =>
                Task.FromResult(items.SingleOrDefault(x => x.Id == id));

            public Task<List<Project>> ListAsync(CancellationToken ct = default) =>
                Task.FromResult(items.ToList());

            public Task AddAsync(Project entity, CancellationToken ct = default)
            {
                items.Add(entity);
                return Task.CompletedTask;
            }

            public Task UpdateAsync(Project entity, CancellationToken ct = default) => Task.CompletedTask;

            public Task DeleteAsync(Project entity, CancellationToken ct = default)
            {
                items.Remove(entity);
                return Task.CompletedTask;
            }
        }

        private sealed class EndpointRepositoryFake : IEndpointRepository
        {
            private readonly List<ApiEndpoint> items = new List<ApiEndpoint>();

            public Task<ApiEndpoint?> GetAsync(Guid id, CancellationToken ct = default) =>
                Task.FromResult(items.SingleOrDefault(x => x.Id == id));

            public Task<List<ApiEndpoint>> ListAsync(CancellationToken ct = default) =>
                Task.FromResult(items.ToList());

            public Task AddAsync(ApiEndpoint entity, CancellationToken ct = default)
            {
                items.Add(entity);
                return Task.CompletedTask;
            }

            public Task UpdateAsync(ApiEndpoint entity, CancellationToken ct = default) => Task.CompletedTask;

            public Task DeleteAsync(ApiEndpoint entity, CancellationToken ct = default)
            {
                items.Remove(entity);
                return Task.CompletedTask;
            }
        }
    }
}
