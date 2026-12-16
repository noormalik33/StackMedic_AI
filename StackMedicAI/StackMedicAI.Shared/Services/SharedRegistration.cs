using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace StackMedicAI.Shared.Services;

public static class SharedRegistration
{
    public static IServiceCollection AddStackMedicShared(this IServiceCollection s, string? baseUrl,
        bool useServerAuthentication = false)
    {
        s.AddScoped(_ => baseUrl == null
            ? new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(90) }
            : new HttpClient { BaseAddress = new Uri(baseUrl) });
        s.AddScoped<ProfilePreferences>();
        s.AddScoped<DeviceSession>();
        s.AddScoped<ApiClient>();
        s.AddAuthorizationCore();
        s.AddCascadingAuthenticationState();
        s.AddScoped<CustomAuthStateProvider>();
        if (!useServerAuthentication)
            s.AddScoped<AuthenticationStateProvider>(p => p.GetRequiredService<CustomAuthStateProvider>());
        s.AddScoped<AuthApiService>();
        s.AddScoped<ProjectApiService>();
        s.AddScoped<EndpointApiService>();
        s.AddScoped<TestingApiService>();
        s.AddScoped<DiagnosticApiService>();
        s.AddScoped<MonitoringApiService>();
        s.AddScoped<KnowledgeApiService>();
        s.AddScoped<NotificationApiService>();
        s.AddScoped<DashboardApiService>();
        s.AddScoped<SignalRService>();
        return s;
    }
}
