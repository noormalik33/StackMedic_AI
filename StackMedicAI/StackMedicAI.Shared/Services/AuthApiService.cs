using StackMedicAI.Application.DTOs;
using StackMedicAI.Shared.Interfaces;

namespace StackMedicAI.Shared.Services;

public class AuthApiService(ApiClient api, ITokenStorage tokens, IOfflineStorage offline,
    SignalRService realtime, DeviceSession session)
{
    public async Task<AuthResponse> LoginAsync(LoginRequest input)
    {
        var server = session.Network.Backend;
        var result = await api.PostAsync<AuthResponse>("api/auth/login", input);
        if (server != session.Network.Backend) throw new InvalidOperationException("Server changed.");
        if (session.Network.IsDevice) await session.ClearAsync();
        else await offline.ClearAsync();
        await realtime.DisconnectAsync();
        if (server != session.Network.Backend) throw new InvalidOperationException("Server changed.");
        await tokens.SetAsync(result.Token);
        session.RequestRefresh();
        return result;
    }

    public Task<AuthResponse> RegisterAsync(RegisterRequest input) =>
        api.PostAsync<AuthResponse>("api/auth/register", input);

    public async Task LogoutAsync()
    {
        try
        {
            if (session.Network.IsDevice) await session.ClearAsync();
            else { await tokens.ClearAsync(); await offline.ClearAsync(); }
        }
        finally { await realtime.DisconnectAsync(); }
    }
}