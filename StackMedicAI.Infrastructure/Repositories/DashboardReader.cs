using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StackMedicAI.Application.DTOs;
using StackMedicAI.Application.Interfaces.Repositories;
using StackMedicAI.Application.Services;
using StackMedicAI.Domain.Enums;
using StackMedicAI.Infrastructure.Persistence;

namespace StackMedicAI.Infrastructure.Repositories;

public sealed class DashboardReader(AppDbContext db) : IDashboardReader
{
    // One consistent PostgreSQL snapshot. Materialize only the narrow shared projections.
    // A null owner is reserved for the Admin controller's system dashboard.
    public async Task<DashboardDto> ReadAsync(Guid? owner, CancellationToken ct)
    {
        var result = await db.Database.SqlQuery<string>($"""
            WITH scope AS (SELECT {owner}::uuid AS uid),
            projects AS (
                SELECT "Id" FROM "Projects", scope WHERE uid IS NULL OR "UserId" = uid
            ), endpoints AS (
                SELECT e."Id", e."Name", e."MonitoringEnabled"
                FROM "ApiEndpoints" e JOIN projects p ON e."ProjectId" = p."Id"
            ), runs AS (
                SELECT r."Id", r."EndpointId", r."CreatedAt", e."Name", r."IsPassed", r."ResponseTimeMs",
                       r."StatusCode", r."ErrorCategory",
                       starts_with(r."RequestMetadata", {RunMetadata.Manual}) AS manual,
                       starts_with(r."RequestMetadata", {RunMetadata.Automatic}) AS automatic
                FROM "ApiTestRuns" r JOIN endpoints e ON r."EndpointId" = e."Id"
            ), issues AS (
                SELECT i."Id", i."CreatedAt", i."Status", r."Name",
                    (r."ErrorCategory" IN ('Timeout','Network') OR r."StatusCode" >= 500) IS TRUE AS critical,
                    r."ErrorCategory" = 'Latency' OR r."StatusCode" = 429 AS warning
                FROM "Incidents" i JOIN runs r ON i."TestRunId" = r."Id"
            ), reports AS (
                SELECT d."Id", d."IncidentId", d."Status", d."CreatedAt", i."Name"
                FROM "DiagnosticReports" d JOIN issues i ON d."IncidentId" = i."Id"
            ), latest AS (
                SELECT DISTINCT ON ("EndpointId") "IsPassed" FROM runs
                ORDER BY "EndpointId", "CreatedAt" DESC, "Id" DESC
            ), activity AS (
                (SELECT "CreatedAt" AS "At", 'Test' AS "Kind", "Name" AS "Endpoint",
                    CASE WHEN "IsPassed" THEN 'Passed' ELSE 'Failed' END AS "Outcome",
                    NULL::uuid AS "IncidentId", "ResponseTimeMs" AS "Milliseconds", "Id"
                    FROM runs ORDER BY "CreatedAt" DESC, "Id" DESC LIMIT 20)
                UNION ALL
                (SELECT "CreatedAt", 'Incident', "Name", CASE "Status"
                    WHEN {(int)IncidentStatus.Resolved} THEN 'Resolved'
                    WHEN {(int)IncidentStatus.Investigating} THEN 'Investigating' ELSE 'Open' END,
                    "Id", NULL, "Id" FROM issues ORDER BY "CreatedAt" DESC, "Id" DESC LIMIT 8)
                UNION ALL
                (SELECT "CreatedAt", 'Diagnostic', "Name", CASE "Status"
                    WHEN {(int)DiagnosticStatus.Completed} THEN 'Completed'
                    WHEN {(int)DiagnosticStatus.Failed} THEN 'Failed'
                    WHEN {(int)DiagnosticStatus.Processing} THEN 'Processing' ELSE 'Pending' END,
                    "IncidentId", NULL, "Id" FROM reports ORDER BY "CreatedAt" DESC, "Id" DESC LIMIT 8)
            )
            SELECT (jsonb_build_object(
                'Projects', (SELECT count(*) FROM projects),
                'Unread', (SELECT count(*) FROM "Notifications" WHERE "UserId" = uid AND NOT "IsRead"),
                'Activity', COALESCE((SELECT jsonb_agg(a ORDER BY "At" DESC, "Id" DESC) FROM activity a), '[]'::jsonb),
                'System', CASE WHEN uid IS NULL THEN jsonb_build_object(
                    'Users', (SELECT count(*) FROM "AspNetUsers"),
                    'Documents', (SELECT count(*) FROM "KnowledgeDocuments"))
                    || (SELECT jsonb_build_object(
                        'Developers', count(*) FILTER (WHERE r."NormalizedName" = 'DEVELOPER'),
                        'Administrators', count(*) FILTER (WHERE r."NormalizedName" = 'ADMIN'))
                        FROM "AspNetUserRoles" m JOIN "AspNetRoles" r ON m."RoleId" = r."Id")
                    || (SELECT jsonb_build_object('Chunks', count(*),
                        'Embeddings', count(*) FILTER (WHERE length("EmbeddingJson") > 2 AND
                        (starts_with("EmbeddingJson", '[') OR starts_with("EmbeddingJson", {"{\"Model\":"}))))
                        FROM "KnowledgeChunks") END)
                || (SELECT jsonb_build_object('Endpoints', count(*),
                    'Enabled', count(*) FILTER (WHERE "MonitoringEnabled")) FROM endpoints)
                || (SELECT jsonb_build_object('Healthy', count(*) FILTER (WHERE "IsPassed"),
                    'Unhealthy', count(*) FILTER (WHERE NOT "IsPassed")) FROM latest)
                || (SELECT jsonb_build_object('Passed', count(*) FILTER (WHERE "IsPassed"),
                    'Failed', count(*) FILTER (WHERE NOT "IsPassed"), 'AverageMs', avg("ResponseTimeMs"),
                    'Manual', count(*) FILTER (WHERE manual), 'Automatic', count(*) FILTER (WHERE automatic)) FROM runs)
                || (SELECT jsonb_build_object('Active', count(*) FILTER (WHERE "Status" <> {(int)IncidentStatus.Resolved}),
                    'Resolved', count(*) FILTER (WHERE "Status" = {(int)IncidentStatus.Resolved}),
                    'Critical', count(*) FILTER (WHERE critical),
                    'Warning', count(*) FILTER (WHERE NOT critical AND warning)) FROM issues)
                || (SELECT jsonb_build_object('Completed', count(*) FILTER (WHERE "Status" = {(int)DiagnosticStatus.Completed}),
                    'Pending', count(*) FILTER (WHERE "Status" = {(int)DiagnosticStatus.Pending}),
                    'Processing', count(*) FILTER (WHERE "Status" = {(int)DiagnosticStatus.Processing}),
                    'FailedReports', count(*) FILTER (WHERE "Status" = {(int)DiagnosticStatus.Failed})) FROM reports)
            )::text AS "Value" FROM scope
            """).ToListAsync(ct);
        var dashboard = JsonSerializer.Deserialize<DashboardDto>(result.Single())!;
        // JSON timestamps with explicit offsets deserialize as local DateTimes.
        foreach (var (index, item) in dashboard.Activity.Index())
            dashboard.Activity[index] = item with { At = item.At.ToUniversalTime() };
        return dashboard;
    }
}
