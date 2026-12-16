using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using System.Text.Json;
using StackMedicAI.Shared.Interfaces;

namespace StackMedicAI.Shared.Services;

public class CustomAuthStateProvider(ITokenStorage tokens) : AuthenticationStateProvider
{
    public override async Task<AuthenticationState> GetAuthenticationStateAsync() => new(Read(await tokens.GetAsync()));

    // Display and cache eligibility only. Online authorization remains with the API.
    public static ClaimsPrincipal Read(string? token)
    {
        try
        {
            if (token?.Split('.') is [_, var segment, _])
            {
                var payload = segment.Replace('-', '+').Replace('_', '/');
                using var doc = JsonDocument.Parse(Convert.FromBase64String(payload.PadRight((payload.Length+3)/4*4,'=')));
                var jwt = doc.RootElement;
                if (jwt.GetProperty("exp").GetInt64() > DateTimeOffset.UtcNow.ToUnixTimeSeconds() &&
                    Guid.TryParse(jwt.GetProperty("sub").GetString(), out var id) && id != Guid.Empty &&
                    jwt.GetProperty("role").GetString() is "Developer" or "Admin")
                {
                    var claims = jwt.EnumerateObject().Select(x => new Claim(x.Name,x.Value.ToString())).ToList();
                    return new ClaimsPrincipal(new ClaimsIdentity(claims,"Client display only","email","role"));
                }
            }
        }
        catch (Exception ex) when (ex is FormatException or JsonException or InvalidOperationException or KeyNotFoundException) { }
        return new ClaimsPrincipal(new ClaimsIdentity());
    }

    public void Refresh() => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
}