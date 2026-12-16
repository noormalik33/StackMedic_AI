using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Shared.Interfaces;
using StackMedicAI.Shared.Services;
using StackMedicAI.Web.Components;
using StackMedicAI.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Add device-specific services used by the StackMedicAI.Shared project
builder.Services.AddSingleton<IFormFactor, FormFactor>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.Cookie.Name = "__Host-StackMedicAI";
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.SlidingExpiration = false;
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITokenStorage, WebTokenStorage>();
builder.Services.AddScoped<IOfflineStorage, WebOfflineStorage>();
builder.Services.AddScoped<IConnectivityService, WebConnectivityService>();
builder.Services.AddStackMedicShared(builder.Configuration["BackendUrl"] ?? "https://localhost:7048/", useServerAuthentication: true);
// Pool transport connections, never cookies or per-user authorization headers.
builder.Services.AddHttpClient("backend", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["BackendUrl"] ?? "https://localhost:7048/");
    client.Timeout = TimeSpan.FromSeconds(90);
}).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
{
    AllowAutoRedirect = false, UseCookies = false,
    PooledConnectionLifetime = TimeSpan.FromMinutes(5),
    ConnectTimeout = TimeSpan.FromSeconds(10)
});
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("backend"));
var app = builder.Build();

// Enable only behind a TLS-only reverse proxy on a private listener.
var httpsAtProxy = builder.Configuration.GetValue<bool>("HttpsAtProxy");
if (httpsAtProxy)
{
    app.Use(async (context, next) =>
    {
        context.Request.Scheme = Uri.UriSchemeHttps;
        await next();
    });
}
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
if (!httpsAtProxy) app.UseHttpsRedirection();
app.MapGet("/health", () => Results.Ok(new { status = "running" }));

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// A browser POST can set the protected cookie before a new interactive circuit starts.
app.MapPost("/session/login", async ([FromForm] string email, [FromForm] string password,
    [FromForm] string? returnUrl, HttpClient http, ITokenStorage tokens, CancellationToken ct) =>
{
    var destination = returnUrl is not null && RedirectHttpResult.IsLocalUrl(returnUrl) ? returnUrl : "/dashboard";
    var retry = "/login?ReturnUrl=" + Uri.EscapeDataString(destination!);
    try
    {
        using var response = await http.PostAsJsonAsync("api/auth/login", new LoginRequest(email, password), ct);
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            return Results.Redirect(retry + "&error=credentials");
        response.EnsureSuccessStatusCode();
        var session = await response.Content.ReadFromJsonAsync<AuthResponse>(ct);
        if (session is null) return Results.Redirect(retry + "&error=unavailable");
        await tokens.SetAsync(session.Token);
        if (session.Role == "Admin" && !destination!.StartsWith("/admin", StringComparison.OrdinalIgnoreCase))
            destination = "/admin";
        if (session.Role != "Admin" && destination!.StartsWith("/admin", StringComparison.OrdinalIgnoreCase))
            destination = "/dashboard";
        return Results.LocalRedirect(destination!);
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
    {
        return Results.Redirect(retry + "&error=unavailable");
    }
});

app.MapPost("/session/logout", async ([FromForm] string action, ITokenStorage tokens) =>
{
    await tokens.ClearAsync();
    return Results.Redirect("/login");
}).RequireAuthorization();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(
        typeof(StackMedicAI.Shared._Imports).Assembly)
    .Add(endpoint =>
    {
        var transport = endpoint.Metadata.OfType<Microsoft.AspNetCore.Http.Connections.HttpConnectionDispatcherOptions>().FirstOrDefault();
        if (transport is not null) transport.CloseOnAuthenticationExpiration = true;
    });

app.Run();
