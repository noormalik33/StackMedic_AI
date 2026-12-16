using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;
using StackMedicAI.API.Controllers;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Services;
using StackMedicAI.Infrastructure.Caching;

namespace StackMedicAI.Tests.UnitTests.Infrastructure;

public class DashboardTests
{
    [Fact]
    public void EmptyHistoryHasNoRateAndLegacyResultsRemainUnclassified()
    {
        Assert.Null(new DashboardDto(0, 0, 0, 0).SuccessRate);
        var data = new DashboardDto(1, 1, 3, 1) { Manual = 1, Automatic = 2 };
        Assert.Equal(75d, data.SuccessRate);
        Assert.Equal(1, data.Tests - data.Manual - data.Automatic);
    }

    [Fact]
    public async Task CachePartitionsByCallerAndScopeAndExpiresOnWrite()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var reader = new Reader();
        var generation = new DashboardGeneration();
        var service = new DashboardService(reader, new MemoryCacheService(memory), generation);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var result = await service.GetAsync(first);
        Assert.Same(result, await service.GetAsync(first));
        await service.GetAsync(second);
        await service.GetSystemAsync(first);
        await service.GetSystemAsync(second);
        generation.Invalidate();
        await service.GetAsync(first);
        Assert.Equal(new Guid?[] { first, second, null, null, first }, reader.Owners);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetAsync(Guid.Empty));
    }

    [Fact]
    public void DashboardAndManagementRequireSpecificRoles()
    {
        var method = typeof(WorkspaceController).GetMethod(nameof(WorkspaceController.Dashboard))!;
        Assert.Equal("Developer", method.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>().Single().Roles);
        Assert.Equal("Admin", typeof(AdminController).GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>().Single().Roles);
    }

    [Fact]
    public async Task RoleEndpointRejectsUnknownRolesAndSelfChangesBeforeAnyDatabaseAccess()
    {
        var actor = Guid.NewGuid();
        var controller = new AdminController(null!, null!, null!, null!, null!)
        {
            ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
            {
                HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext
                {
                    User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
                        [new System.Security.Claims.Claim("sub", actor.ToString())], "test"))
                }
            }
        };
        Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestResult>(
            await controller.ChangeRole(Guid.NewGuid(), new RoleChange("Owner"), default));
        Assert.IsType<Microsoft.AspNetCore.Mvc.ForbidResult>(
            await controller.ChangeRole(actor, new RoleChange("Developer"), default));
        Assert.IsType<Microsoft.AspNetCore.Mvc.ForbidResult>(
            await controller.ChangeRole(actor, new RoleChange("Admin"), default));
    }

    [Fact]
    public async Task UnapprovedContentCannotBeIndexed()
    {
        var indexer = new StackMedicAI.Infrastructure.RAG.DocumentIndexer(null!, null!);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            indexer.IndexAsync(new StackMedicAI.Domain.Entities.KnowledgeDocument { Approved = false }));
    }

    private sealed class Reader : IDashboardReader
    {
        public List<Guid?> Owners { get; } = [];
        public Task<DashboardDto> ReadAsync(Guid? owner, CancellationToken ct)
        {
            Owners.Add(owner);
            return Task.FromResult(new DashboardDto(0, 0, 0, 0));
        }
    }
}