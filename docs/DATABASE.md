# Database

Supabase hosts PostgreSQL. Identity and the application share Infrastructure/Persistence/AppDbContext. JWTs are issued by the API. Keep the Npgsql connection string in API User Secrets or deployment environment variables.

```mermaid
erDiagram
  AspNetUsers ||--o{ AspNetUserRoles : has
  AspNetRoles ||--o{ AspNetUserRoles : grants
  AspNetUsers ||--o{ Projects : owns
  Projects ||--o{ ApiEndpoints : contains
  ApiEndpoints ||--o{ ApiTestRuns : records
  ApiEndpoints ||--o{ TestCases : describes
  ApiTestRuns ||--o{ Incidents : triggers
  Incidents ||--o{ DiagnosticReports : explains
  Incidents ||--o{ VerifiedSolutions : references
  AspNetUsers ||--o{ Notifications : receives
  KnowledgeDocuments ||--o{ KnowledgeChunks : contains
```

The ERD shows logical ownership. Project.UserId and Notification.UserId identify recipients. AppDbContext explicitly maps ProjectId, EndpointId, TestRunId, IncidentId and DocumentId relationships. Identity also manages claims, role claims, logins and tokens. GUIDs identify records. Never use an ID alone as proof of ownership.

Runs retain outcome, timing and request context. Incidents link to failed runs. Reports store state, analysis and source JSON. Chunks hold text and EmbeddingJson. Notifications carry read state. Avoid exposing raw request headers, secrets or response bodies in exports.

## Compatibility and operations

Phase 8A compared 111 columns across 17 mapped tables with zero type differences. All three migrations through AddApiHealthMonitoring matched, with no pending model changes. This was a read-only projection check. Constraints and large-table execution plans require separate review.

For an existing database, inspect migration history before planning changes. No migration or reset is needed to reproduce the verification. On an empty development database only, configure the API first and run `dotnet run --project StackMedicAI.API -- --init-db` to apply schema setup and create roles. Never use that command as a connectivity probe.

For a small read-only latency check run `SELECT count(*) FROM "KnowledgeDocuments" WHERE "Approved"` on an open connection. Separate connection setup from command timing.

MAUI stores encrypted read-only snapshots in SQLite scoped to backend and account. SecureStorage protects local credentials and key material. Sync requires connectivity. Offline execution, edits and cloud inference are unavailable.
