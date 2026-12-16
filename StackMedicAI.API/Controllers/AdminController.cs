using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Services;
using StackMedicAI.Infrastructure.Identity;
using StackMedicAI.Infrastructure.Persistence;
using StackMedicAI.Infrastructure.RAG;
using StackMedicAI.Domain.Entities;

namespace StackMedicAI.API.Controllers;

[Authorize(Roles = "Admin"), ApiController, Route("api/admin")]
public class AdminController(AppDbContext db, DocumentIndexer indexer, UserManager<ApplicationUser> users,
    DashboardService dashboard, DashboardGeneration generation) : ControllerBase
{
    private Guid Actor => Guid.Parse(User.FindFirst("sub")!.Value);
    private IQueryable<Guid> Members(string role) =>
        from m in db.UserRoles join r in db.Roles on m.RoleId equals r.Id
        where r.NormalizedName == role select m.UserId;

    [HttpGet("dashboard"), HttpGet("reports")]
    public Task<DashboardDto> Dashboard(CancellationToken ct) => dashboard.GetSystemAsync(Actor, ct);

    [HttpGet("users")]
    public async Task<IActionResult> UsersList(CancellationToken ct, string? search = null, string? role = null,
        int page = 0)
    {
        if (page is < 0 or > 1000000 || role is not (null or "" or "Admin" or "Developer")) return BadRequest();
        var query = db.Users.AsNoTracking();
        var actor = Actor;
        var admins = Members("ADMIN");
        var developers = Members("DEVELOPER");
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(u => u.FullName.ToUpper().Contains(term) ||
                (u.NormalizedEmail != null && u.NormalizedEmail.Contains(term)));
        }
        if (role == "Admin") query = query.Where(u => admins.Contains(u.Id));
        if (role == "Developer") query = query.Where(u => developers.Contains(u.Id));
        return Ok(await query.OrderBy(u => u.Email).ThenBy(u => u.Id).Skip(page * 20).Take(21)
            .Select(u => new AccountRow(u.Id, u.Email, u.FullName, u.EmailConfirmed,
                admins.Contains(u.Id), developers.Contains(u.Id), u.Id == actor)).ToListAsync(ct));
    }

    [HttpPut("users/{id:guid}/role")]
    public async Task<IActionResult> ChangeRole(Guid id, RoleChange input, CancellationToken ct)
    {
        if (input.Role is not ("Admin" or "Developer")) return BadRequest();
        if (Actor == id) return Forbid();
        // Recheck the caller inside the same serializable transaction as the membership changes.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var admins = Members("ADMIN");
        if (!await admins.ContainsAsync(Actor, ct)) return Forbid();
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        var current = await users.GetRolesAsync(user);
        if (input.Role == "Developer" && current.Contains("Admin") && await admins.CountAsync(ct) <= 1)
            return Conflict();
        if (!current.Contains(input.Role) && !(await users.AddToRoleAsync(user, input.Role)).Succeeded)
            return Conflict();
        // Match the existing CLI promotion. Admin takes precedence at login.
        if (input.Role == "Developer" && current.Contains("Admin") &&
            !(await users.RemoveFromRoleAsync(user, "Admin")).Succeeded) return Conflict();
        await tx.CommitAsync(ct);
        generation.Invalidate();
        return NoContent();
    }

    [HttpGet("knowledge")]
    public async Task<IActionResult> Knowledge(CancellationToken ct, int page = 0)
    {
        if (page is < 0 or > 1000000) return BadRequest();
        return Ok(await db.KnowledgeDocuments.OrderBy(x => x.Title).ThenBy(x => x.Id)
            .Skip(page * 20).Take(21).Select(x => new DocumentRow(x.Id, x.Title, x.SourceUrl, x.Approved,
                db.KnowledgeChunks.Count(c => c.DocumentId == x.Id),
                db.KnowledgeChunks.Count(c => c.DocumentId == x.Id && (c.EmbeddingJson.StartsWith("[") || c.EmbeddingJson.StartsWith("{\"Model\":")) &&
                    c.EmbeddingJson.Length > 2))).ToListAsync(ct));
    }

    [HttpPost("knowledge/{id:guid}/index")]
    public async Task<IActionResult> Index(Guid id, CancellationToken ct)
    {
        var doc = await db.KnowledgeDocuments.FindAsync([id], ct);
        if (doc is null) return NotFound();
        if (!doc.Approved) return Conflict();
        await indexer.IndexAsync(doc, ct);
        return NoContent();
    }

    public record KnowledgeInput(string Title, string Content, string SourceUrl);

    [HttpPost("knowledge")]
    public async Task<IActionResult> AddKnowledge(KnowledgeInput input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Content) || input.Content.Length > 30000) return BadRequest();
        var doc = new KnowledgeDocument { Title = input.Title, Content = input.Content,
            SourceUrl = input.SourceUrl, Approved = true };
        db.KnowledgeDocuments.Add(doc);
        await db.SaveChangesAsync(ct);
        await indexer.IndexAsync(doc, ct);
        return Ok(new { doc.Id });
    }

    [HttpGet("projects")] public async Task<IActionResult> Projects() => Ok(await db.Projects.ToListAsync());
    [HttpGet("endpoints")] public async Task<IActionResult> Endpoints() => Ok(await db.ApiEndpoints
        .Select(e => new { e.Id, e.ProjectId, e.Name, e.HttpMethod, e.MonitoringEnabled }).ToListAsync());
    [HttpGet("incidents")] public async Task<IActionResult> Incidents() => Ok(await db.Incidents.ToListAsync());
    [HttpGet("solutions")] public async Task<IActionResult> Solutions() => Ok(await db.VerifiedSolutions.ToListAsync());
    [HttpGet("settings")] public IActionResult Settings() => Ok(new { mode = "Approved GET demos only" });
}