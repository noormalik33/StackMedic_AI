using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.WebUtilities;
using StackMedicAI.Shared.Interfaces;

namespace StackMedicAI.Web.Services;

public sealed class WebTokenStorage(AuthenticationStateProvider state, IHttpContextAccessor accessor) : ITokenStorage
{
    private const string TokenClaim = "stackmedic:access_token";

    // Circuit calls (including SignalR reconnects) must use the circuit user, not an ambient request.
    public async Task<string?> GetAsync()
    {
        var user = (await state.GetAuthenticationStateAsync()).User;
        return user.Identity?.IsAuthenticated == true ? user.FindFirstValue(TokenClaim) : null;
    }

    // Only called in the HTTP login handler with the result of the server-to-server API login.
    public Task SetAsync(string token)
    {
        using var payload = JsonDocument.Parse(WebEncoders.Base64UrlDecode(token.Split('.')[1]));
        var jwt = payload.RootElement;
        var expires = DateTimeOffset.FromUnixTimeSeconds(jwt.GetProperty("exp").GetInt64());
        var identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme, "email", "role");
        foreach (var name in new[] { "sub", "email", "role" })
            identity.AddClaim(new Claim(name, jwt.GetProperty(name).GetString()!));
        identity.AddClaim(new Claim(TokenClaim, token));

        return accessor.HttpContext!.SignInAsync(new ClaimsPrincipal(identity),
            new AuthenticationProperties { ExpiresUtc = expires, AllowRefresh = false });
    }

    public Task ClearAsync() => accessor.HttpContext!.SignOutAsync();
}
