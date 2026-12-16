using Microsoft.Extensions.DependencyInjection; using Microsoft.Extensions.Configuration; using Microsoft.EntityFrameworkCore; using StackMedicAI.Application.Interfaces.Repositories; using StackMedicAI.Application.Interfaces.Services; using StackMedicAI.Application.Services; using StackMedicAI.Infrastructure.Persistence; using StackMedicAI.Infrastructure.Repositories; using StackMedicAI.Infrastructure.ApiTesting; using StackMedicAI.Infrastructure.BackgroundJobs; using StackMedicAI.Infrastructure.Caching; using StackMedicAI.Infrastructure.RAG; using StackMedicAI.Infrastructure.AI.Services; using StackMedicAI.Infrastructure.AI.Agents; using StackMedicAI.Infrastructure.Monitoring; namespace StackMedicAI.Infrastructure;
public static class DependencyInjection
{
    public static IServiceCollection AddStackMedicInfrastructure(this IServiceCollection services,
        IConfiguration configuration, Func<IServiceProvider, bool>? retryReads = null)
    {
        services.AddDbContext<AppDbContext>((provider, options) =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string missing"), postgres =>
            {
                // Retry an individual read once. Never replay writes or background jobs.
                if (retryReads?.Invoke(provider) == true)
                    postgres.EnableRetryOnFailure(1, TimeSpan.FromSeconds(1), null);
            }));
        services.AddMemoryCache(); services.AddSingleton<ICacheService,MemoryCacheService>();services.AddSingleton<IBackgroundQueue,BackgroundQueue>();services.AddHostedService<DiagnosticBackgroundWorker>();services.AddHostedService<ApiHealthWorker>();services.AddHttpClient<IApiTestingService,ApiTestingService>().ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false});services.AddHttpClient<IEmbeddingService,EmbeddingService>();services.AddScoped<IRagService,RagService>();services.AddScoped<DocumentIndexer>();services.AddScoped<SemanticKernelService>();services.AddScoped<DiagnosticAgent>();services.AddScoped<IAiDiagnosticService,AiDiagnosticService>();services.AddScoped<TestGeneratorService>();services.AddScoped<IMonitoringService,MonitoringService>();
services.AddScoped<IDiagnosticCompletionService>(sp=>sp.GetRequiredService<SemanticKernelService>());
services.AddScoped<IProjectRepository,ProjectRepository>();
services.AddSingleton<DashboardGeneration>();
services.AddScoped<IDashboardReader,DashboardReader>();
services.AddScoped<IRunHistoryReader,RunHistoryReader>();
services.AddScoped<IEndpointRepository,EndpointRepository>(); services.AddScoped<ITestRunRepository,TestRunRepository>(); services.AddScoped<IIncidentRepository,IncidentRepository>(); services.AddScoped<IDiagnosticRepository,DiagnosticRepository>(); services.AddScoped<IKnowledgeRepository,KnowledgeRepository>(); services.AddScoped<INotificationRepository,NotificationRepository>();
services.AddScoped<ProjectService>(); services.AddScoped<EndpointService>(); services.AddScoped<TestExecutionService>(); services.AddScoped<IncidentService>(); services.AddScoped<DiagnosticService>(); services.AddScoped<DashboardService>(); services.AddScoped<SolutionService>(); return services;}}
