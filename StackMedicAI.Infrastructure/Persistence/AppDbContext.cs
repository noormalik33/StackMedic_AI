using Microsoft.AspNetCore.Identity; using Microsoft.AspNetCore.Identity.EntityFrameworkCore; using StackMedicAI.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore; using StackMedicAI.Domain.Entities; namespace StackMedicAI.Infrastructure.Persistence; public class AppDbContext(DbContextOptions<AppDbContext> options, StackMedicAI.Application.Services.DashboardGeneration? generation = null):IdentityDbContext<ApplicationUser,IdentityRole<Guid>,Guid>(options) {
public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
{
    var count = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    if (count > 0) generation?.Invalidate();
    return count;
}
public DbSet<Project> Projects => Set<Project>();
public DbSet<ApiEndpoint> ApiEndpoints => Set<ApiEndpoint>();
public DbSet<ApiTestRun> ApiTestRuns => Set<ApiTestRun>();
public DbSet<Incident> Incidents => Set<Incident>();
public DbSet<DiagnosticReport> DiagnosticReports => Set<DiagnosticReport>();
public DbSet<TestCase> TestCases => Set<TestCase>();
public DbSet<KnowledgeDocument> KnowledgeDocuments => Set<KnowledgeDocument>();
public DbSet<KnowledgeChunk> KnowledgeChunks => Set<KnowledgeChunk>();
public DbSet<VerifiedSolution> VerifiedSolutions => Set<VerifiedSolution>();
public DbSet<Notification> Notifications => Set<Notification>();
protected override void OnModelCreating(ModelBuilder b){base.OnModelCreating(b);
b.Entity<ApiEndpoint>().Property(x=>x.MonitoringIntervalSeconds).HasDefaultValue(60);
b.Entity<ApiEndpoint>().HasOne<Project>().WithMany().HasForeignKey(x=>x.ProjectId);
b.Entity<ApiTestRun>().HasOne<ApiEndpoint>().WithMany().HasForeignKey(x=>x.EndpointId);
b.Entity<Incident>().HasOne<ApiTestRun>().WithMany().HasForeignKey(x=>x.TestRunId);
b.Entity<DiagnosticReport>().HasOne<Incident>().WithMany().HasForeignKey(x=>x.IncidentId);
b.Entity<TestCase>().HasOne<ApiEndpoint>().WithMany().HasForeignKey(x=>x.EndpointId);
b.Entity<KnowledgeChunk>().HasOne<KnowledgeDocument>().WithMany().HasForeignKey(x=>x.DocumentId);
b.Entity<VerifiedSolution>().HasOne<Incident>().WithMany().HasForeignKey(x=>x.IncidentId);
}}

