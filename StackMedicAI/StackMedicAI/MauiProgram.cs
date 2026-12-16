using StackMedicAI.Shared.Interfaces;
using Microsoft.Extensions.Logging;
using StackMedicAI.Services;
using StackMedicAI.Shared.Services;

namespace StackMedicAI
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            // Add device-specific services used by the StackMedicAI.Shared project
            builder.Services.AddSingleton<IFormFactor, FormFactor>();

            builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            builder.Services.AddSingleton<ITokenStorage, SecureTokenStorage>();
            builder.Services.AddSingleton<IOfflineStorage, LocalDatabaseService>();
            builder.Services.AddSingleton<ConnectivityService>();
            builder.Services.AddSingleton<IConnectivityService>(sp => sp.GetRequiredService<ConnectivityService>());
            builder.Services.AddScoped<IOfflineSyncService, OfflineSyncService>();
            builder.Services.AddStackMedicShared(null);
            return builder.Build();
        }
    }
}

