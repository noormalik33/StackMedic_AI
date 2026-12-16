using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using StackMedicAI.Infrastructure;
using StackMedicAI.Infrastructure.Identity;
using StackMedicAI.Infrastructure.Persistence;
using StackMedicAI.Application.Interfaces.Services;
using StackMedicAI.API.Hubs;
using StackMedicAI.API.Services;
using Microsoft.EntityFrameworkCore;
var builder = WebApplication.CreateBuilder(args.Where(x=>x is not ("--init-db" or "--index-knowledge" or "--promote-admin")).ToArray());
var key = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Set Jwt:Key using user-secrets (32+ bytes).");
if(Encoding.UTF8.GetByteCount(key)<32) throw new InvalidOperationException("JWT key too short");
builder.Services.AddHttpContextAccessor();
builder.Services.AddStackMedicInfrastructure(builder.Configuration, provider =>
    provider.GetRequiredService<IHttpContextAccessor>().HttpContext?.Request.Method == HttpMethods.Get);
builder.Services.AddIdentityCore<ApplicationUser>(o=>{o.User.RequireUniqueEmail=true;o.Password.RequiredLength=8;}).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AppDbContext>().AddSignInManager();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>{o.MapInboundClaims=false;o.TokenValidationParameters=new(){ValidateIssuer=true,ValidIssuer="StackMedicAI",ValidateAudience=true,ValidAudience="StackMedicAI",ValidateLifetime=true,ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),NameClaimType="sub",RoleClaimType="role",ClockSkew=TimeSpan.FromSeconds(30)};o.Events=new JwtBearerEvents{
    OnTokenValidated = async context =>
    {
        var principal = context.Principal!;
        if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var id) ||
            principal.FindFirst("role")?.Value is not ("Admin" or "Developer"))
        {
            context.Fail("Invalid account.");
            return;
        }
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        // Reuse the request-scoped connection for the role check and the read.
        // Never hold a connection for the lifetime of a WebSocket.
        var request = context.HttpContext.Request;
        if (HttpMethods.IsGet(request.Method) && request.Path.StartsWithSegments("/api"))
            await db.Database.OpenConnectionAsync(context.HttpContext.RequestAborted);
        var roles = await (from m in db.UserRoles join r in db.Roles on m.RoleId equals r.Id
                           where m.UserId == id select r.Name).ToListAsync(context.HttpContext.RequestAborted);
        var effective = roles.Contains("Admin") ? "Admin" : roles.Contains("Developer") ? "Developer" : null;
        if (effective == null || !principal.IsInRole(effective)) context.Fail("Sign in again.");
    },
    OnMessageReceived=c=>{if(c.HttpContext.Request.Path.StartsWithSegments("/hubs/monitoring"))c.Token=c.Request.Query["access_token"].FirstOrDefault() ?? c.Token;return Task.CompletedTask;}};});
builder.Services.AddAuthorization();builder.Services.AddControllers();builder.Services.AddSignalR();builder.Services.AddSingleton<Microsoft.AspNetCore.SignalR.IUserIdProvider, SubjectUserIdProvider>();builder.Services.AddScoped<IRealtimeService,SignalRNotificationService>();
var webOrigin = builder.Configuration["Cors:WebOrigin"];
if (!string.IsNullOrWhiteSpace(webOrigin))
{
    if (!Uri.TryCreate(webOrigin, UriKind.Absolute, out var origin) ||
        origin.Scheme != Uri.UriSchemeHttps || origin.UserInfo.Length != 0 ||
        origin.Host.Contains('*') || webOrigin != origin.GetLeftPart(UriPartial.Authority))
        throw new InvalidOperationException("Cors:WebOrigin requires an exact HTTPS origin without a trailing slash.");

    builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
        policy.WithOrigins(webOrigin).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
}
var app=builder.Build();
app.UseExceptionHandler(handler=>handler.Run(async ctx=>{var error=ctx.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;ctx.Response.StatusCode=error switch{UnauthorizedAccessException=>403,KeyNotFoundException=>404,ArgumentException=>400,InvalidOperationException=>400,_=>500};await ctx.Response.WriteAsJsonAsync(new{error="Request could not be completed. Check server logs."});}));
app.UseRouting();
if (!string.IsNullOrWhiteSpace(webOrigin)) app.UseCors();
app.UseAuthentication();app.UseAuthorization();app.MapControllers();app.MapHub<MonitoringHub>("/hubs/monitoring").RequireAuthorization();app.MapGet("/health",()=>Results.Ok(new{status="running"}));
if(args.Contains("--index-knowledge")){
using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();var indexer=scope.ServiceProvider.GetRequiredService<StackMedicAI.Infrastructure.RAG.DocumentIndexer>();
var file=builder.Configuration["KnowledgeFile"]??Path.Combine(app.Environment.ContentRootPath,"..","KnowledgeBase","Datasets","api_error_knowledge.json");
using var json=System.Text.Json.JsonDocument.Parse(await File.ReadAllTextAsync(file));
foreach(var item in json.RootElement.EnumerateArray()){var title=item.GetProperty("title").GetString()!;var source=item.GetProperty("sourceUrl").GetString()!;var doc=await db.KnowledgeDocuments.FirstOrDefaultAsync(x=>x.Title==title&&x.SourceUrl==source);if(doc==null){doc=new StackMedicAI.Domain.Entities.KnowledgeDocument{Title=title,SourceUrl=source,Content=item.GetProperty("content").GetString()!,Approved=true};db.KnowledgeDocuments.Add(doc);await db.SaveChangesAsync();}if(!doc.Approved)continue;await indexer.IndexAsync(doc);Console.WriteLine($"Indexed {title}");}return;}
if(args.Contains("--promote-admin")){using var scope=app.Services.CreateScope();var users=scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();var email=builder.Configuration["AdminEmail"]??throw new InvalidOperationException("Supply --AdminEmail=<registered email>");var user=await users.FindByEmailAsync(email)??throw new InvalidOperationException("Register account first");var result=await users.AddToRoleAsync(user,"Admin");if(!result.Succeeded)throw new InvalidOperationException(string.Join("; ",result.Errors.Select(x=>x.Description)));Console.WriteLine("Admin role assigned. Sign in again.");return;}
if(args.Contains("--init-db")){using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();if((await db.Database.GetPendingMigrationsAsync()).Any()) await db.Database.MigrateAsync(); else if(!db.Database.GetMigrations().Any()) await db.Database.EnsureCreatedAsync();var roles=scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();foreach(var role in new[]{"Developer","Admin"})if(!await roles.RoleExistsAsync(role))await roles.CreateAsync(new IdentityRole<Guid>(role));return;}
app.Run();
public partial class Program {}
