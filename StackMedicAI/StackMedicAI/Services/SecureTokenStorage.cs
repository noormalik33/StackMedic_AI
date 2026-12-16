using StackMedicAI.Shared.Interfaces;

namespace StackMedicAI.Services;

public sealed class SecureTokenStorage(IConnectivityService connectivity) : ITokenStorage
{
    private const string Key = "stackmedic_token";
    private const string Origin = "stackmedic_token_origin";

    public async Task<string?> GetAsync()
    {
        try
        {
            var server = await SecureStorage.Default.GetAsync(Origin);
            // Before device configuration existed only localhost was supported.
            if ((server ?? "https://localhost:7048/") != connectivity.Backend?.AbsoluteUri) return null;
            return await SecureStorage.Default.GetAsync(Key);
        }
        catch
        {
            // A restored Android backup can lack its original keystore keys.
            await ClearAsync();
            return null;
        }
    }

    public async Task SetAsync(string token)
    {
        var backend = connectivity.Backend ?? throw new InvalidOperationException("Configure the API first.");
        SecureStorage.Default.Remove(Key);
        await SecureStorage.Default.SetAsync(Origin, backend.AbsoluteUri);
        await SecureStorage.Default.SetAsync(Key, token);
    }

    public Task ClearAsync()
    {
        SecureStorage.Default.Remove(Key);
        SecureStorage.Default.Remove(Origin);
        return Task.CompletedTask;
    }
}