# StackMedicAI Project Progress

## Previously Verified

- All nine projects build successfully.
- Supabase `InitialCreate` migration applied.
- All 18 database tables created.
- Admin and Developer roles verified.
- Registration and login tested.
- JWT authentication verified.
- HTTP 401, 403, and 200 authorization tests passed.

## Current Configuration Result

- Persisted `Pooling=false` in `StackMedicAI.API` User Secrets under `ConnectionStrings:DefaultConnection`.
- Preserved all other connection parameters and the JWT key.
- Verified database connectivity using the persisted Development configuration through the API `--init-db` path; completed successfully with exit code 0.
- No secret values were exposed during the update or verification.

## Project and API Endpoint Management — Verified Implementation

### Implemented and Verified

- Developer project REST CRUD: create, list, details, edit, and delete.
- Project ownership validation prevents developers from accessing or modifying another developer's projects.
- Project-scoped API endpoint REST CRUD: register, list, edit, and delete.
- HTTP method allow-list and expected status-code validation.
- HTTPS endpoint URL validation with credential and fragment rejection.
- SSRF protection for private, loopback, link-local, IPv4-mapped IPv6, unresolved, and unsafe redirect destinations.
- Outbound API testing keeps automatic redirects disabled and uses the existing HTTPS demo allow-list.
- Razor project and endpoint pages are connected to the REST API with loading indicators, validation, success messages, and error handling.
- Removed the legacy duplicate project routes so the dedicated project controller is the single `/api/projects` route.

### Build Results

- `StackMedicAI.Application`: passed.
- `StackMedicAI.Infrastructure`: passed.
- `StackMedicAI.API`: passed.
- `StackMedicAI.Shared`: passed.
- `StackMedicAI.Web`: passed.
- `StackMedicAI.Tests`: passed.

### Automated Test Results

- Command: `dotnet test StackMedicAI.Tests.csproj --no-restore --logger console;verbosity=minimal`.
- Total: 18 tests.
- Passed: 18.
- Failed: 0.
- Skipped: 0.
- Coverage included project and endpoint CRUD, ownership isolation, authorization behavior, input validation, and SSRF/redirect protections.

### NuGet Vulnerability Audit

- Command: `dotnet list .\StackMedicAI.slnx package --vulnerable --include-transitive`.
- NU1902 package: `Microsoft.AspNetCore.Identity.EntityFrameworkCore` version `10.0.0`, Moderate severity, advisory `GHSA-47j5-f64q-w7xc` / `CVE-2026-136581`.
- Compatible first fixed version: `10.0.16` for the .NET 10 package line. No package upgrade was performed.
- Related transitive findings also reported: `Microsoft.Extensions.Identity.Core` `10.0.0` with the same Moderate advisory and `10.0.16` first fixed version, plus High advisories `GHSA-fq9x-gv3c-8fxr`; `Microsoft.Extensions.Validation` `10.0.0` with High advisory `GHSA-rqwp-67g9-2w53`.
- Package versions remain unchanged pending approval.

## NuGet Security Maintenance — Completed

### Verified Package Changes

- `StackMedicAI.Infrastructure/StackMedicAI.Infrastructure.csproj`
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore`: `10.0.0` → `10.0.16`.
  - `Microsoft.EntityFrameworkCore`: `10.0.0` → `10.0.16` to resolve the required EF Core dependency alignment.
  - `Microsoft.Extensions.Caching.Memory`: `10.0.0` → `10.0.16` to resolve the required dependency alignment.
- `StackMedicAI/StackMedicAI.Shared/StackMedicAI.Shared.csproj`
  - Added direct `Microsoft.Extensions.Validation` `10.0.16` override for the vulnerable transitive dependency.
- `StackMedicAI/StackMedicAI/StackMedicAI.csproj`
  - Added direct `Microsoft.Extensions.Validation` `10.0.16` override for Android and Windows targets.
  - Corrected the primary project SDK to `Microsoft.NET.Sdk`.
  - Preserved `UseMaui=true`, Android and Windows target frameworks, existing Razor/Blazor integration, MAUI assets, and the Razor SDK declaration.

### Final Validation Results

- Complete solution restore: passed.
- All nine projects built successfully.
- Android MAUI target `net10.0-android`: passed.
- Windows MAUI target `net10.0-windows10.0.19041.0`: passed.
- Automated tests: **18 total, 18 passed, 0 failed, 0 skipped**.
- Vulnerability audit command: `dotnet list .\StackMedicAI.slnx package --vulnerable --include-transitive`.
- Vulnerability audit result: all nine projects reported no vulnerable packages from the configured sources.
- Existing authentication and authorization test coverage remained passing; no credentials or tokens were exposed.

### Preserved Configuration

- `Directory.Build.props` unchanged.
- Android long-path intermediate output workaround at `C:\SMBuild\StackMedicAI\obj` preserved.
- Semantic Kernel, Gemini, SignalR, SQLite, Npgsql, database configuration, migrations, database records, credentials, and completed functionality preserved.

## API Testing Engine

- Migration `20261212134001_EnhanceApiTestingEngine` (`EnhanceApiTestingEngine`) was reviewed as additive-only and applied successfully through the existing Supabase/Npgsql configuration. `dotnet ef migrations list` shows both `20261206085620_InitialCreate` and `20261212134001_EnhanceApiTestingEngine`; a subsequent `dotnet ef database update` reported that no migrations were pending.
- `ApiEndpoints` now stores nullable `RequestHeaders`, `QueryParameters`, and `RequestBody`. `ApiTestRuns` now stores nullable `ResponseBody`, `ErrorDetails`, `RequestMetadata`, plus defaulted `ExecutionStatus` and `LatencyMs`; existing columns, tables, relationships, and records were preserved.
- The execution engine supports GET, POST, PUT, PATCH, DELETE, HEAD, and OPTIONS, bounded request bodies/metadata, query parameters, non-sensitive headers, response capture, expected status comparison, latency thresholds, timeout/network/HTTP error classification, redacted persisted details, and ownership-filtered history.
- Added authenticated `POST /api/tests/run` and `GET /api/tests/history` endpoints and connected the Blazor API tester/history pages with loading states, validation, summaries, filtering, response details, and error handling.
- DemoAPI functional verification with `curl.exe`: `/api/demo/success` returned 200, `/api/demo/server-error` returned 500, `/api/demo/slow` completed in 2.022432 seconds, and `POST /api/demo/echo` returned 200.
- Security verification: existing unsafe/redirecting URL tests remain passing; request headers omit sensitive names, body/error redaction and size bounds are covered by unit tests, endpoint ownership remains enforced by `TestExecutionService`, and the only local DemoAPI trust path requires Development plus the explicitly configured `STACKMEDICAI_TRUSTED_DEMO_ORIGIN` origin.

## Verification results

- Targeted API testing and integration tests: 4 passed, 0 failed, 0 skipped.
- Full automated test suite: 21 passed, 0 failed, 0 skipped.
- API, Web, Infrastructure, and Tests projects built successfully after the changes. The full solution build previously encountered the MAUI Android toolchain error `Xamarin.Android.D8.targets(87,5): error MSB6006: "java.exe" exited with code 1`; the targeted MAUI project was subsequently rebuilt successfully with 0 errors. No MAUI SDK, package, path, or Android long-path configuration was changed.
- Remaining limitations: direct `information_schema` verification through `psql` was unavailable because `psql.exe` is not installed; migration application and EF migration-history/no-pending checks completed successfully. Live authenticated Supabase test execution was not repeated to avoid creating additional test data; the authenticated routes and persistence paths are covered by the existing API test host and unit suite.

## Monitoring and Incident Management Update

- Applied `20261212142712_AddApiHealthMonitoring` to the configured Supabase database. EF migration history contains `20261212142712_AddApiHealthMonitoring`, and `dotnet ef migrations list` reports no pending migrations.
- EF application output confirmed `MonitoringIntervalSeconds` was created with database default `60`. A direct PowerShell Npgsql metadata probe was attempted but could not load its assembly dependencies; no additional database operation was performed.
- The existing monitoring worker now uses cycle-overlap gating, bounded concurrency, per-endpoint dependency scopes, cancellation propagation, endpoint-level exception isolation, durable monitoring timestamps, active-incident checks, and recovery handling. Existing GET/HEAD, opt-in, API Testing Engine, and SSRF protections were preserved.
- `MonitoringService` now rejects disabled endpoints and non-GET/HEAD methods before executing a check.
- Focused monitoring tests: **3 passed, 0 failed, 0 skipped**.
- Complete automated test suite: **24 passed, 0 failed, 0 skipped**.
- API build succeeded with three existing CS9113 warnings in `WorkspaceController.cs`; no monitoring-related build errors occurred.
- Remaining monitoring limitations: the database has no incident uniqueness constraint, so cross-process duplicate prevention remains application-level; direct information-schema verification was not available because `psql.exe` is not installed.

## Incident Management Enhancement

- Centralized failed-run incident creation in `IncidentService.CreateForFailedRunAsync`, shared by manual API tests and automatic monitoring.
- Active incidents are checked by endpoint before creation, preventing duplicate active incidents and duplicate failure notifications within the existing persistence model.
- Centralized recovery in `IncidentService.RecoverAsync`; only active incidents are resolved and recovery notifications are emitted when a recovery changes incident state.
- Standardized severity classification for timeout/network and HTTP 5xx failures (`Critical`), latency/429 failures (`Warning`), and other failures (`Major`). Existing diagnostic response summaries remain preserved.
- Manual incident resolution now executes an ownership-checked retest through `TestExecutionService` and resolves only when the retest actually passes. The previous hardcoded `true` value was removed.
- Incident listing, details, resolution, and retest execution continue to enforce authenticated developer authorization and project ownership.
- Implemented `IncidentServiceTests` for duplicate prevention, severity, automatic recovery idempotence, verified retest resolution, and ownership isolation.
- Incident-management targeted tests: **3 passed, 0 failed, 0 skipped**.
- Complete automated test suite after incident changes: **27 passed, 0 failed, 0 skipped**.
- API build after incident changes: succeeded with the existing three CS9113 warnings in `WorkspaceController.cs`.
- Remaining limitations: duplicate protection is application-level because no additional database constraint was approved; concurrent independent application instances could still require a future transactional/constraint-based solution, which was not introduced.

## Notifications, SignalR, and Shared UI Update

- Notifications remain persisted through the existing notification repository and are now returned with type and timestamp metadata.
- Added authenticated, developer-only notification endpoints for unread count, marking one notification read, and marking all owned notifications read. Ownership is checked before updates; list and count operations filter by the authenticated user.
- Extended the existing user-targeted SignalR service with `NotificationReceived` delivery while preserving `ApiTestCompleted`. Manual API test results now publish to the authenticated user, and centralized incident creation/recovery publishes user-specific failure and recovery notifications.
- Automatic monitoring now invalidates the existing `dashboard:{userId}` cache after persisting each health result.
- Restricted `MonitoringHub` to authenticated Developer users and retained subject-based user IDs; private events use `Clients.User(...)` and are never broadcast globally.
- Added shared SignalR automatic reconnect/state events, token-provider authentication, connection serialization, and disposal. Shared pages unsubscribe handlers and dispose their connections.
- Replaced notification, monitoring, and incident raw/placeholder views with functional Blazor components containing loading, empty, error, status, timestamp, read/unread, monitoring configuration, and retest-resolution states.
- Added notification ownership and read/unread controller tests. Complete automated test suite after this phase: **30 passed, 0 failed, 0 skipped**.
- Backend/API, Shared, and Web builds succeeded. The API build retains the existing three `WorkspaceController.cs` CS9113 warnings; Application retains the existing nullable warning in `ProjectService.cs`.
- SignalR live end-to-end multi-user verification was not run; automated coverage verifies persisted notification ownership/read behavior, while user routing is enforced by the authorized hub and `Clients.User` implementation.

## AI Diagnostic Agent and Gemini Integration

- Verified the existing Gemini/Semantic Kernel integration uses `AI:ModelId` and `AI:ApiKey` through the existing `SemanticKernelService`; no API key or credential value was printed.
- Development user secrets currently contain `Jwt:Key` and `ConnectionStrings:DefaultConnection`, but no `AI:ModelId` or `AI:ApiKey`. Live Gemini execution was therefore not attempted. Required configuration is `dotnet user-secrets set "AI:ModelId" "<approved Gemini model id>"` and `dotnet user-secrets set "AI:ApiKey" "<private Gemini API key>"`, executed locally without exposing the values.
- Added a diagnostic completion abstraction so deterministic tests can mock the AI provider without contacting Gemini.
- Enhanced the diagnostic agent to return validated structured JSON containing possible causes, severity, safe recommended steps, uncertainty, and only approved knowledge-source URLs.
- Diagnostic prompts include only status, timing, error category, summary, and retrieved approved knowledge evidence; request headers, request bodies, response bodies, credentials, JWTs, and tokens are excluded.
- Added configuration validation, empty-response handling, a 30-second linked timeout, cancellation propagation, and graceful failure persistence for missing configuration, provider failures, and malformed/incomplete responses.
- Centralized failed incident creation now queues one diagnostic job for both manual and automatic failures. Existing diagnostic processing skips pending, processing, and completed reports to prevent duplicate diagnostic reports.
- Added ownership-protected `GET /api/diagnostics/{incidentId}` retrieval and a functional AI Assistant page with pending, completed, failed, loading, empty, and error states.
- Implemented deterministic mocked-provider `DiagnosticAgentTests` for structured output, source validation, incomplete responses, and sensitive prompt-data exclusion. These are mocked tests, not live Gemini verification.
- Final complete automated test suite: **32 passed, 0 failed, 0 skipped**.
- Final API/Infrastructure/Application/Tests build succeeded with the existing API CS9113 warnings. Shared and Web builds also succeeded. No Android or Windows MAUI targets were built.
- Remaining blockers: Gemini credentials are not configured, so live Gemini smoke testing remains pending. No new schema changes or migrations were introduced.

## Gemini Configuration and RAG Completion

- Re-verified development User Secrets without printing values: `AI:ApiKey`, `AI:ModelId`, and `AI:EmbeddingModel` are absent; only existing non-AI secret names were observed. Live Gemini and embedding smoke tests were not run because credentials/models are not configured. Configure locally with `dotnet user-secrets set "AI:ApiKey" "<private key>"`, `dotnet user-secrets set "AI:ModelId" "<compatible Gemini chat model>"`, and `dotnet user-secrets set "AI:EmbeddingModel" "<compatible Gemini embedding model>"` from the appropriate project directory.
- Hardened embedding, chunking, approval-gated indexing, vector validation, cancellation/timeout/rate-limit handling, approved-document retrieval, cosine scoring, duplicate-document grouping, and source attribution. Existing KnowledgeBase documents are reused and chunks are replaced per document without creating duplicate documents.
- Completed structured read-only AI test suggestions. The existing workspace route returns validated JSON suggestions and the API tester displays them with an explicit no-auto-execution notice; generated requests are never executed automatically.
- Added deterministic RAG tests for cosine similarity, invalid vectors, chunking, and validation. Complete automated suite: **38 passed, 0 failed, 0 skipped**.
- Final solution build succeeded. No packages, migrations, or MAUI configuration were changed.

## Offline Storage, Caching, and Background Queue Verification

- Inspected only current source files under the solution root; backup, `bin`, `obj`, `.vs`, generated, and build directories were excluded.
- Confirmed the current persistence provider remains PostgreSQL through `UseNpgsql`; no SQLite provider or offline database implementation currently exists in the source, so no SQLite migration or package change was introduced.
- Hardened the existing memory cache against blank keys and non-positive lifetimes while preserving TTL-based eviction and removal behavior.
- Hardened the bounded background queue to reject empty job IDs and retain cancellation-aware backpressure and FIFO ordering.
- Added deterministic cache and queue tests. Targeted `net10.0` test-project build succeeded; complete suite: **41 passed, 0 failed, 0 skipped**.

## SQLite Offline Storage and Dashboard Completion

- Verified that SQLite offline storage was partially implemented, not complete. The MAUI `LocalDatabaseService` already uses `stackmedic.db3`, while Web uses an in-memory fallback; both now satisfy the same `IOfflineStorage` contract including safe per-key removal.
- Preserved user isolation through login/logout cache clearing and token-gated dashboard access. Logout still disposes SignalR, clears the token, and clears local cached data before account switching.
- Dashboard offline behavior now explicitly reports `Online` or `Offline read-only` and records the last successful synchronization timestamp. Cached dashboard data remains read-only when the API is unavailable.
- Added the missing authorized `/admin` dashboard component linking to existing user and knowledge administration pages.
- Connectivity-aware dashboard fallback and existing synchronization service were preserved. Full project/entity synchronization for projects, endpoints, test results, and diagnostic reports remains a blocker: only dashboard snapshot synchronization is currently implemented, and no new schema or package changes were introduced.
- Targeted Shared, Web, and Tests `net10.0` builds succeeded. Complete automated suite: **41 passed, 0 failed, 0 skipped**.


## 2026-12-14 Web authentication and Monitoring navigation

- Web uses ASP.NET Core cookie authentication and authorization middleware with the interactive server authentication state provider. Antiforgery-protected forms establish and clear a Secure, HttpOnly session after server-side API login. The encrypted ticket expires with the API JWT. The shared API and SignalR clients obtain the bearer token from the circuit user. MAUI retains its existing provider.
- Monitoring and notification consumers now fetch their lists independently of SignalR. Pages unsubscribe on disposal and leave the shared connection to its scope. Monitoring ignores superseded loads and offers Refresh. Notifications derive unread totals from the same owned list.
- A read-only Supabase probe timed out once and recovered. Enabled a single Npgsql transient retry for GET requests only. Kept connection settings, schema, authentication checks and background writes unchanged. Before the final restart, two enabled endpoints had both been monitored after startup and their new run count rose from 5 to 8 with no active monitoring page.
- API, Shared and Web net10.0 builds succeeded. The rebuild reported three existing CS9113 warnings in WorkspaceController. Regression tests passed 41 of 41 with zero skipped. No full MAUI build, package changes or migrations.
- Restarted API on https://localhost:7048 and Web on https://localhost:7086. Health and login returned 200. All six anonymous protected URLs redirected to login with local return paths. Anonymous API monitoring returned 401 and login POST without antiforgery returned 400.
- Headless Chrome with the built Web application and an isolated local API fixture verified credential rejection, authenticated return to Monitoring, three Monitoring to History and back cycles, direct visits and refresh on Monitoring, History, Projects, Diagnostics, Knowledge and Notifications, unread count and logout. The fixture required its bearer token and deliberately failed hub negotiation. No verified live demo login was available, so authenticated Supabase page data and live SignalR delivery were not tested end to end.


## 2026-12-14 Phase 1 — Test History and AI Diagnostics

- Kept the existing authenticated routes, incident creation and recovery rules, and background diagnostic processing. Added an owner-scoped history reader that joins projects, endpoints, test runs, incidents and reports by their stored IDs. A failed run links to its own incident only. Repeated failures without a new incident do not inherit another run's report. Incident-specific lookup includes retries and bypasses the existing latest-100 list limit.
- New manual executions (including user-initiated retests) and automatic checks write an explicit source marker plus method and URL in the existing RequestMetadata field. History shows Unknown for older unmarked runs. It uses the original method and URL when available and labels fallback endpoint settings. Names come from the current project and endpoint. Request URLs omit query values, fragments and user information. No records were backfilled.
- History shows HTTP status when available, ResponseTimeMs, execution outcome, details and a View Diagnostic Report action for linked failures. Diagnostics and AI Assistant share readable severity, causes, recommended solutions, uncertainty and validated HTTP(S) source links. Missing, malformed, pending and failed reports have explicit fallbacks.
- Both views have responsive cards, search, filters, newest-first ordering, refresh, loading and empty states. Timestamps use the browser or WebView time zone with the UTC offset for the event date. UTC remains labeled if local zone detection is unavailable.
- Targeted net10.0 builds succeeded for Application, Infrastructure, API, Shared, Web and Tests using isolated bin/Phase1 output and no restore. Existing warnings were CS8604 in ProjectService and three CS9113 warnings in WorkspaceController. Regression suite passed 55 of 55 with zero skipped (41 existing and 14 new). Query tests intercepted Npgsql commands before execution to check ownership, joins and incident filtering without a database connection.
- Headless Chrome passed 14 checks against the built Web app and an isolated local API fixture requiring its test bearer token. Checks covered login redirect, ordering, legacy response time, seasonal offsets, filtering, the exact incident and run, source links, malformed and missing reports, mobile layout, the AI Assistant route, empty results, load errors and refresh recovery.
- No live authenticated Supabase, Gemini, SignalR delivery or MAUI device verification was performed in this phase. No database writes by the verification steps, migrations, package changes, MAUI configuration changes or full MAUI build. Existing running API and Web instances were left in place and need a normal rebuild and restart to serve these changes.


## 2026-12-14 Phase 2 — Incident Management and Notifications

### Implemented

- The developer sidebar now links to Incidents and shows the unread alert count. The incident list and detail routes use the Phase 1 run context and local time components. They show project, endpoint, sanitized request URL, method, failed run, HTTP result, error category, severity, status, opening time, recorded recovery time and latest report. Filters cover project, endpoint, severity and status. The list is newest first.
- Open incidents can move to Investigating. Both states remain active until a passing test resolves them through the shared recovery path. Manual resolution retests the owned endpoint. Bounded per-endpoint locking serializes automatic and manual transitions within this API process. Repeated failures during an active incident do not produce another opening alert.
- New failure, recovery and diagnostic-ready alerts store versioned event details in the existing notification Message field, including endpoint and incident IDs and a report ID for completed diagnostics. The recovery alert creation time records when recovery was detected. Plain legacy messages remain readable without guessed links or recovery times. No schema changes or backfills.
- Notifications show read status, local time, related endpoint, incident and diagnostic links. Count, list and mark-all queries are user scoped. Mark-all uses a single database update. The JWT-authenticated Developer hub sends per-user notifications and change events. The sidebar and live pages refresh after connection or reconnection, unsubscribe on disposal and retain REST actions when disconnected.
- Only the latest failed diagnostic can be retried through the owned incident. The existing bounded queue reserves the incident through worker completion. A retry appends a report and retains earlier attempts. Successful completion sends a diagnostic-ready alert. Failed attempts refresh the live views without publishing provider error details. Queue reservations and incident locks are in-process and do not coordinate independent API instances.

### Changed files

- Application DTOs — IncidentDto.cs, NotificationDto.cs. Services — IncidentService.cs, DiagnosticService.cs. Interfaces — IBackgroundQueue.cs, IRealtimeService.cs, IDiagnosticRepository.cs, INotificationRepository.cs, IRunHistoryReader.cs.
- Infrastructure repositories — EfRepository.cs, DiagnosticRepository.cs, NotificationRepository.cs, RunHistoryReader.cs. Background jobs — BackgroundQueue.cs, DiagnosticBackgroundWorker.cs.
- API controllers — IncidentsController.cs, NotificationsController.cs, DiagnosticsController.cs, WorkspaceController.cs. Services — SignalRNotificationService.cs.
- Shared layout — MainLayout.razor, AlertLink.razor. Developer pages — Incidents.razor, Notifications.razor, Diagnostics.razor, AiAssistant.razor. Shared services — SignalRService.cs, NotificationApiService.cs, DiagnosticApiService.cs.
- Tests — IncidentServiceTests.cs, IncidentNotificationTests.cs, RunHistoryQueryTests.cs. Progress log — PROJECT_PROGRESS.md.

### Compilation and deferred verification

- Targeted net10.0 builds with --no-restore and isolated bin/Phase2 output succeeded for Tests and Web, including Application, Infrastructure, API and Shared dependencies. Web reported zero warnings and errors. The final Tests build reported zero errors and the three existing CS9113 warnings in WorkspaceController. The initial dependency build also reported the known ProjectService CS8604 warning. No new package, MAUI configuration or migration changes.
- No tests were run in Phase 2. Defer the full regression suite including new lifecycle, notification reference, queue and query tests. Verify authenticated browser navigation, filtering, responsive cards, local times, legacy records, report retries, read actions and session persistence during final testing.
- Also deferred to final testing are live Supabase queries and persistence, role and owner isolation, overlapping manual and automatic failures and recovery, Gemini and RAG success and failure retries, multi-user and multi-tab SignalR delivery, unread counts, reconnects, logout and disposal, plus MAUI build and device verification. Existing running instances were not restarted.


## 2026-12-14 Phase 3 — Developer and Admin dashboards

### Implementation and database integration

- Developer GET /api/dashboard/stats takes the owner from the authenticated subject. EF Core joins projects to endpoints, runs, incidents and reports with the owner predicate applied in SQL. Unread alerts use the same user ID. Dashboard queries aggregate counts and average response milliseconds and project at most 20 recent tests, eight incidents and eight reports without bodies, headers, analysis or request URLs.
- The shared /dashboard shows projects, endpoint and monitoring totals, test outcomes, response time, active and resolved incidents, AI states including pending and unread alerts. Manual and automatic counts use the existing versioned RunMetadata prefixes. Other sources remain unknown. Empty histories have no rate or average. The success percentage covers all test executions and cannot establish monitored uptime.
- Responsive meters show test outcomes, severity across all incidents using the Phase 2 classification rules, and latest recorded test per endpoint including untested endpoints. Response bars use test order. Recent lists and a merged timeline use creation times with current status and shared local timestamps. SignalR completion and change events refresh the developer view. Quick actions target /create-project, /register-endpoint, /api-tester, /test-history, /incidents, /diagnostics, /monitoring and /notifications.
- Admin GET /api/admin/dashboard includes system totals, recent operational activity, Identity memberships and knowledge totals. GET /api/admin/users supports search, role and zero-based page. GET /api/admin/knowledge provides document metadata and chunk and embedding counts. Both lists request 20 rows and one lookahead. POST /api/admin/knowledge/{id}/index reuses DocumentIndexer for approved records only. Reindexing replaces that document’s chunks through the existing service. No live indexing was performed.
- Shared admin pages show full name, email, confirmation status, memberships, document sources, approval and index state. Identity has no registration timestamp. Stored embedding counts use nonempty serialized array markers and do not verify vector quality. Index status is inferred from persisted chunks and embeddings. No new approval workflow or deletion controls.

### Authorization and caching

- Developer and Admin routes, sidebar and Web and MAUI sign-in destinations follow the session role. API JWT validation checks current Identity memberships, adding a database read per authenticated request. Admin takes precedence as in existing login. PUT /api/admin/users/{id}/role accepts Admin or Developer through UserManager, blocks self-changes, rechecks the caller and protects the last administrator inside a serializable transaction. Promotion retains Developer membership like the CLI, so membership counts can overlap. Demotion ensures Developer membership. Changed users need to sign in again. Existing cookie displays and connected hubs may persist until refresh, reconnect or expiry.
- DashboardService uses separate user and admin caller keys with 30-second absolute expiration. Saved changes, bulk notification reads and committed role edits invalidate the in-process generation. Concurrent reads from earlier generations cannot repopulate current entries. Global invalidation favors consistency over hit rate during frequent writes. Other instances and external changes rely on expiration. Existing transient GET retry remains enabled. Failed reads are not cached and writes are not automatically replayed.
- Developer offline snapshots use a session token digest in the key and retain the synchronization time. Transport failure or timeout can show a read-only snapshot. HTTP authorization failures do not trigger offline fallback. Admin data has no offline fallback.

### Files

- New files — Application/Interfaces/Repositories/IDashboardReader.cs, Infrastructure/Repositories/DashboardReader.cs, Shared/Pages/Developer/DashboardSummary.razor and Distribution.razor, Tests/UnitTests/Infrastructure/DashboardTests.cs.
- Updated Application — DTOs/DashboardDto.cs, Services/DashboardService.cs and RunMetadata.cs.
- Updated Infrastructure — DependencyInjection.cs, Persistence/AppDbContext.cs, Repositories/NotificationRepository.cs.
- Updated API — Program.cs, Controllers/AdminController.cs and WorkspaceController.cs.
- Updated Shared — Layout/MainLayout.razor, Pages/Auth/Login.razor, Pages/Developer/Dashboard.razor, Pages/Admin/AdminDashboard.razor, ManageUsers.razor and ManageKnowledge.razor, Services/DashboardApiService.cs, wwwroot/css/stackmedic.css.
- Updated Web/Program.cs, Tests/UnitTests/Infrastructure/RunHistoryQueryTests.cs and PROJECT_PROGRESS.md.

### Compilation and deferred verification

- Targeted net10.0 builds of StackMedicAI.Tests and StackMedicAI.Web with --no-restore and isolated bin/Phase3 output succeeded, including affected Application, Infrastructure, API and Shared dependencies. The first Tests build reported four warnings and no errors. Final incremental Tests and Web builds each reported zero warnings and errors. No solution or MAUI builds, schema changes, migrations, database writes, package changes or running service restarts.
- Added tests for empty and mixed history metrics, cache isolation and invalidation, developer and admin authorization attributes, rejected self and invalid role changes, unapproved indexing and intercepted Npgsql owner-scoped aggregate translation. Compiled only. No regression tests executed.
- Defer full regression execution, live Supabase translation and aggregate accuracy, concurrent role changes and last-admin protection, cross-account isolation, transient failures, offline snapshots, session persistence, browser navigation and charts, Gemini indexing, SignalR refresh and reconnection, Android and Windows builds and runtime verification to final testing. Running services require a normal rebuild and restart to serve Phase 3.

## 2026-12-14 Phase 4 — AI, Semantic Kernel and RAG

### Knowledge and retrieval

- Preserved the seven original entries and added 15 Markdown documents under KnowledgeBase/Documents and matching entries in KnowledgeBase/Datasets/api_error_knowledge.json. The 22-entry local dataset covers additional HTTP statuses 405, 408, 409, 415, 422, 502 and 504, latency, DNS, TLS, connection failures, JWT, database errors, CORS and upstream troubleshooting. Each guide links its reference. Sources checked include RFC 9110, RFC 8725, RFC 9525, MDN, PostgreSQL SQLSTATE documentation, libcurl and NGINX.
- No database indexing, database changes, Gemini requests or embedding generation performed. The expanded set becomes available in database-backed views after a separate authorized import/index run. The existing CLI preserves matching documents and skips unapproved ones. Future indexing stores model and vector together in the existing EmbeddingJson column. Admin counts recognize both formats. Legacy vectors have unknown provenance and remain stored. Approved title matches work without vectors. Reindex with the configured model for semantic matching.
- Retrieval streams approved projections, prioritizes matching HTTP codes and topic words, accepts compatible finite nonzero semantic vectors at cosine 0.65 or higher, and limits results to three distinct documents, URLs and excerpts. Only approved HTTPS references supplied to the model and explicitly cited are retained for new reports. No invented sources when retrieval is unavailable. The threshold needs evaluation with real embeddings.

### Diagnostics, assistant and operations

- DiagnosticAgent uses recorded HTTP outcome, elapsed time, allowlisted category and incident state. Observations and severity come from application logic. Generated hypotheses, recommended checks, uncertainty and references are parsed and bounded. Raw summaries, request and response bodies, credentials and endpoint URLs are excluded from model inputs. Reference excerpts are treated as untrusted data, screened and supplied via a Semantic Kernel input variable. Screening is heuristic. Review suggestions before acting.
- The Developer assistant uses guided questions over recent owned incidents and existing reports. It can request read-only test suggestions for the associated endpoint. The API tester clears stale selections and keeps execution behind Run test. Suggestions are advisory, restricted to GET, HEAD and OPTIONS, deduplicated and cached for five minutes per project, endpoint and relevant settings. No model-created request execution.
- Diagnostics supports an owned POST api/diagnostics/{incidentId}/generate for missing attempts, including saturated queue recovery. Failed-report retry retains latest-ID checks and requires a 30-second age. The bounded queue declines overflow and releases failed reservations. The worker backs off on dequeue errors. Chat and embedding guards bound concurrency and time, with cooldowns for quota and timeout. Processing failures store safe messages. Cancellation propagates from API testing. Existing JWT, role, ownership, SSRF, notification and offline mechanisms remain in place.
- Queue reservations, cooldowns and suggestion caching are process-local. Full queues may require a manual request. Abrupt termination or database write failure can leave a processing record requiring review. Retrieval scans approved projections and is intended for the current small corpus. The Knowledge Base page filters approved excerpts up to 1,200 characters. Historical reports retain their saved references.

### Files and verification

- API — Program.cs, Controllers/AdminController.cs, WorkspaceController.cs and DiagnosticsController.cs.
- Application — DTOs/KnowledgeDto.cs and DiagnosticContent.cs, Interfaces/Services/IEmbeddingService.cs and IAiDiagnosticService.cs, Services/DiagnosticService.cs.
- Infrastructure — AI/Agents/DiagnosticAgent.cs, AI/Services/AiDiagnosticService.cs, SemanticKernelService.cs, TestGeneratorService.cs and new ProviderGuard.cs, RAG/EmbeddingService.cs, DocumentIndexer.cs and RagService.cs, Repositories/DashboardReader.cs, BackgroundJobs/BackgroundQueue.cs and DiagnosticBackgroundWorker.cs, ApiTesting/ApiTestingService.cs.
- Shared — Layout/MainLayout.razor, Services/DiagnosticApiService.cs and Pages/Developer/AiAssistant.razor, KnowledgeBase.razor, ApiTester.razor, Diagnostics.razor and DiagnosticSections.razor. Updated this progress log.
- Tests — updated DiagnosticAgentTests.cs approval fixture and added UnitTests/AI/Phase4Tests.cs for vector compatibility, ranking, source and fact validation, malformed JSON, sensitive text, read-only filtering, caching, cancellation and quota cooldown.
- Targeted net10.0 builds with --no-restore and bin/Phase4 output succeeded. Tests and API dependencies reported four warnings and zero errors. Web and Shared reported zero warnings and errors. No test execution, solution or MAUI build, schema, package, plugin or Git changes.
- Deferred to final verification — regression execution, authorized indexing and model compatibility, Gemini and Semantic Kernel behavior, citation and threshold evaluation, Supabase queries, cancellation, provider failures, saturated queue recovery, owner isolation, browser and device flows, SignalR and offline regression checks. Phase 5 retains the premium, visually rich, industrial-level enterprise UI requirement. No Phase 5 redesign started.

## 2026-12-14 Phase 5 — Shared enterprise UI redesign

### Application shell and design system

- Shared/wwwroot/css/stackmedic.css centralizes dark and light color tokens, typography, spacing, forms, table layouts, responsive breakpoints, chart styling, focus indicators and reduced-motion behavior. New Shared/wwwroot/shell.js initializes theme and desktop rail preferences from local storage, supports mobile navigation, Escape dismissal and native confirmation dialogs. Web/Components/App.razor and the MAUI wwwroot/index.html load the same assets. Mobile zoom is enabled.
- Updated Shared/Layout/MainLayout, AlertLink, Sidebar, NavMenu, BottomNav, AdminLayout and AuthLayout. New Razor components Brand, Glyph, SideLinks, LoadingState, StatusPill and ConfirmAction provide the shared identity, inline SVG icons, role-specific links, loading states, status badges and confirmations. The shell includes breadcrumbs, collapsible navigation, notification counts, account menu and dismissible feedback. Profile retains the existing Web and device sign-out flows.
- Redesigned Home, Auth/Login, Auth/Register, NotFound, Developer/Profile and Web/Components/Pages/Error. Preserved the antiforgery-protected Web session forms, device authentication, JWT and existing role destinations.

### Screens and workflows

- Developer/Dashboard, DashboardSummary, Distribution, new Metric and Admin/AdminDashboard use the existing role-specific API responses and developer offline snapshots. New visuals include response time with keyboard-accessible sample details, outcome, severity and endpoint health rings, activity timeline and recent records. Success measures test results. The trend displays the latest returned executions in sequence.
- Developer/Projects, CreateProject, ProjectDetails, ApiEndpoints, RegisterEndpoint and new EndpointTable and RequestEditor use existing project and endpoint services. Responsive tables, search, edit flows and destructive action confirmations replace the previous cards. Endpoint editing opens the tester with the selected record. Saving updates the registered configuration, including subsequent monitoring requests. The editor checks for changed settings before updating and retains current monitoring options. The existing API has no atomic concurrency token.
- Developer/ApiTester now separates saved configuration, manual execution, validated JSON input, HTTP outcome, latency, errors and read-only suggestions. Run saved test uses the persisted endpoint. Editing, AI suggestions and navigation never execute a test. New ResponseView formats returned JSON and preserves partial or plain text. Developer/TestCases, TestHistory and RunHeader display structured records, endpoint and source labels, filters, sorting, ten-item history pages and diagnostic links. Filtering and pagination operate on the returned dataset.
- Developer/Monitoring separates enabled state from the latest available result in test history, uses shared local timestamps and supports interval updates. Initial health requires a history read. Missing results remain unavailable. Incidents, Notifications, Diagnostics, DiagnosticDetails and DiagnosticSections retain ownership-scoped data, lifecycle controls, retries, evidence, uncertainty, citations, read actions and realtime updates. KnowledgeBase uses searchable approved excerpts. AiAssistant presents guided conversational turns over saved reports, with explicit read-only suggestion requests. It does not implement open-ended Gemini chat.
- Admin/ManageUsers and ManageKnowledge retain role controls, filtering, approval state, indexing and paging. Indexing now requires confirmation. Admin/ManageProjects, ManageEndpoints, ManageIncidents, VerifiedSolutions, Settings, new SystemRecords and Reports replace raw JSON views with searchable records, server configuration and operational charts. Read-only resources remain read-only.

### Compilation, limitations and deferred verification

- Targeted StackMedicAI.Web net10.0 build with --no-restore and isolated bin/Phase5 output compiled Shared and dependencies. Initial build succeeded with the existing ProjectService.cs CS8604 warning. Final incremental build succeeded with zero warnings and zero errors. Static route review found no missing literal navigation targets. No full solution, MAUI build, package, migration, backend contract, database, credential, plugin, Git or MAUI configuration changes.
- No live rendering or runtime tests performed. Defer visual review on desktop, Windows and Android, mobile drawer and keyboard focus, contrast and zoom, responsive tables, chart tooltips, theme persistence, deep links and session transitions. Verify endpoint saves and manual execution, JSON rendering, dialogs, toasts, monitoring, history filters, incident recovery, AI and RAG, admin controls, SignalR, offline fallback and full regression coverage during final testing. Existing running services were not restarted.

## 2026-12-14 Phase 6 — Android, Windows and SQLite offline access

### Device connectivity and lifecycle

- The MAUI sign-in and registration screens now offer API connection settings while signed out. Enter the trusted HTTPS API base URL, including any deployment prefix. Windows initially uses https://localhost:7048/ and virtual Android devices use the emulator host alias https://10.0.2.2:7048/. Physical devices require a reachable address. A certificate trusted by the device and valid for the selected hostname or IP is necessary. A localhost certificate generally will not cover the emulator alias. No TLS bypass, private machine address, manifest, package or build-path changes.
- Platform connectivity events and a bounded GET health probe determine API reachability. Local networks can work without public internet access. Network and application stop events cancel requests, pause probes and disconnect the device hub. Resume rechecks availability. Device transitions recreate the active protected view, so unsaved edits may be lost. Reconnection restores authorized reads and SignalR, with no queued changes or automatic replay of mutations.
- Phase 5 shared UI retains its responsive rail, drawer, theme preferences, forms and charts. Touch controls, chart targets, keyboard-friendly input sizing and safe-area spacing were adjusted. Connection banners distinguish offline snapshots, synchronization and incomplete refreshes. Network-only screens are gated. Offline testing, AI generation, diagnostic retries, monitoring changes and edits are disabled. Saved AI reports and guided answers remain readable.

### Cache scope and authentication

- Reused stackmedic.db3 and the existing CacheEntry schema. Five developer resources refresh on authenticated startup, login, reconnect, explicit sync and coalesced workspace changes. These are the projects and endpoints lists, returned test history, diagnostic reports and dashboard statistics. Local projections support project details, filtered endpoints and monitoring. Online incident-specific report reads also cache that view. The list fallback is limited to reports actually returned by the API. History and reports may be partial. Administrative data is excluded.
- MAUI JWT storage remains in platform SecureStorage and is bound to the configured backend. Snapshot keys include backend, role, token digest and resource. SQLite payloads use AES-GCM with a separate SecureStorage key. Older plaintext dashboard entries are retired on database initialization. Logout, session replacement, detected expiry and authenticated 401/403 responses cancel prior work and clear the token, cache key and entries. An offline device cannot discover server-side role revocation until it reconnects. Offline access requires a previously authenticated unexpired session. Storage failures can leave incomplete offline coverage.
- Synchronization is per resource. The banner shows the oldest snapshot used during the offline session and a conservative time across the five updated resources when online. Data may change between requests. Background checks and revalidation require the app to be active. Web keeps its existing server authentication, backend configuration and in-memory dashboard fallback. The shared suggestion client now uses the existing POST api/ai/generate-tests route.

### Changed files

- MAUI — MauiProgram.cs, App.xaml.cs, Services/ConnectivityService.cs, SecureTokenStorage.cs, LocalDatabaseService.cs and OfflineSyncService.cs.
- Shared — Interfaces/IConnectivityService.cs, Services/ApiClient.cs, AuthApiService.cs, CustomAuthStateProvider.cs, DashboardApiService.cs, SharedRegistration.cs, SignalRService.cs, TestingApiService.cs and new DeviceSession.cs.
- Shared UI — _Imports.razor, Routes.razor, wwwroot/css/stackmedic.css, Layout/MainLayout.razor, AlertLink.razor, ConfirmAction.razor and new BackendSettings.razor, DeviceBridge.razor and DeviceStatus.razor. Auth/Login and Register. Developer/Profile, Dashboard, Projects, ProjectDetails, ApiEndpoints, EndpointTable, ApiTester, Monitoring, TestHistory, Diagnostics and AiAssistant. Updated PROJECT_PROGRESS.md.

### Compilation and deferred verification

- Targeted Web net10.0 build with --no-restore and bin/Phase6 output compiled Shared and dependencies. Initial build reported the existing ProjectService.cs CS8604 warning. Final incremental build succeeded with zero errors and warnings. Direct Roslyn compilation of MAUI Services source files against cached Android and Windows references succeeded separately. Each reported CS1701 for SQLite-net referencing System.Runtime 8 against the .NET 10 reference set. These checks exclude startup, XAML, native linking and packaging. No full MAUI or solution build, workloads, database changes, runtime calls or Git operations.
- Final verification must cover Android and Windows target builds, app startup and lifecycle, emulator and physical-device TLS, LAN connectivity, backend switching, local storage encryption and restoration, logout and account isolation, expired and revoked roles, partial synchronization, failed storage writes, SignalR recovery, interrupted requests, offline controls, responsive layouts and theme persistence. Web, device and comprehensive regression execution remain deferred.

## 2026-12-14 Phase 7 — Docker and deployment readiness

- StackMedicAI.API/Dockerfile provides Linux .NET 10 SDK and non-root ASP.NET runtime stages for api (default), web and demo. BuildKit selects the requested project graph. The root .dockerignore admits server sources, UI assets and Knowledge Base inputs only. Production uses environment configuration and Warning logging to limit request logging. No local settings, secrets, MAUI output or backups are needed.
- compose.yaml runs API and Web with dropped capabilities, loopback ports, restart policies and HTTP probes. Web waits for API health. Web cookie and antiforgery keys persist in web-keys. Protect the host volume with encryption and restricted access. The API reads KnowledgeFile at /app/KnowledgeBase/Datasets/api_error_knowledge.json. Guides are in /app/KnowledgeBase/Documents. Startup does not migrate, seed or index.
- API Program.cs accepts Cors__WebOrigin for one exact HTTPS origin. Omit WEB_ORIGIN to disable cross-origin browser access. Web Program.cs adds /health and an explicit HTTPS proxy mode. REST and authenticated SignalR use BackendUrl together.

### Deployment from the solution root (Phase 8 or later)

Use Docker Compose v2 with BuildKit on a trusted host. Copy the blank template once with `Copy-Item .env.example .env` if .env does not exist. Restrict access before filling it, or inject the variables from the deployment secret store. Use single quotes in .env for literal values containing dollar signs. Never share .env, container inspection output or rendered Compose configuration. Environment values are visible to Docker administrators.

- SUPABASE_CONNECTION_STRING must use the existing Supabase Npgsql database and credentials. Retain Pooling=false and use verified TLS with the appropriate trusted CA. JWT_KEY must be the private signing key of at least 32 UTF-8 bytes. Issuer and audience remain StackMedicAI. No local database service.
- Supply GEMINI_API_KEY, GEMINI_MODEL_ID and GEMINI_EMBEDDING_MODEL together for live AI. Empty settings leave provider functionality unavailable. Only API receives these secrets.
- BACKEND_URL defaults to http://api:8080/ on the private Compose bridge. Keep the trailing slash. For a remote API use its trusted HTTPS base URL. WEB_ORIGIN, if needed, is the public Web origin such as https://web.example.com without a path or trailing slash.
- Configure a host reverse proxy with trusted certificates before serving users. Redirect public HTTP to HTTPS at the edge, reject unknown hosts, preserve Host and forward only HTTPS-originated traffic to Web on 127.0.0.1:8080. HttpsAtProxy assumes that boundary. Direct HTTP is for probes only. Route a separate HTTPS API hostname to 127.0.0.1:8081 for device clients and set their API URL accordingly. Support WebSocket upgrades and long-lived connections on /_blazor and /hubs/monitoring, restrict browser Origin at the proxy and omit query strings from logs. Keep the private network isolated. Adjust WEB_PORT, API_PORT and DEMO_PORT if needed.
- Use one API instance because monitoring, queues and caches are process-local. Stop other monitoring instances before deployment. Normal workers can write to Supabase on startup. Plan downtime for updates and allow jobs to drain.

```powershell
docker compose config --quiet
docker compose build
docker compose up -d --wait
docker compose ps
# Optional local DemoAPI
docker compose --profile demo up -d --build --wait
# Deploy an update after refreshing source or runtime settings
docker compose up -d --build --wait
# Stop and remove services while retaining keys
docker compose --profile demo down
```

DemoAPI responds at http://127.0.0.1:8082/api/demo/success. Production endpoint protections still reject private demo targets. API and Web probe /health. Probes check HTTP liveness only. Compose does not restart an unhealthy process until it exits.

### Verification deferred to Phase 8

Static review only. No builds, container execution, tests, migration, indexing, database access, package updates or MAUI path changes. Verify Compose parsing, all three builds, image contents and permissions, key persistence after recreation, health and restart behavior, Supabase TLS, secure login and logout, UI assets, CORS, device access, SignalR reconnect, Gemini and knowledge retrieval. Run full regression and remaining Phases 1–6 checks separately.


## 2026-12-15 Phase 8A — Backend verification and automated regression

- C drive had 9.31 GB free before builds. SDK 10.0.401 built Tests and Web with --no-restore and isolated bin/Phase8A output. Domain, Application, Infrastructure, API, Tests, Shared and Web all succeeded. Web and Shared built cleanly. The initial Tests dependency build reported four warnings and zero errors. ProjectValidator now declares its existing null handling and WorkspaceController no longer requests three unused services. The affected Tests dependency build finished with zero warnings and zero errors.
- Full original suite passed 67/67. Review found that quoted JSON fields, complete bearer and cookie values and API key header spelling variants could escape redaction. Updated Infrastructure/ApiTesting/Redactor.cs and added two cases to ApiTestingEngineTests.cs. Final full suite via dotnet test StackMedicAI.Tests --no-build --no-restore -p:OutputPath=bin/Phase8A/ passed 69 of 69, failed 0, skipped 0. No tests removed or assertions relaxed. Malformed or truncated JSON with sensitive markers is conservatively masked. Existing stored data is unchanged.
- Reviewed JWT validation and role rechecks, protected routes and owner checks, HTTPS destination allowlist and disabled redirects, caller-specific dashboard caching and invalidation, queue reservations, worker release, incident gates and latest failed report retry checks (30 seconds). Automated coverage includes anonymous rejection, role restrictions, ownership, unsafe URLs, cache separation, queue and incident lifecycle. Multi-instance deduplication remains outside the process-local safeguards. Live authenticated sessions and simultaneous requests were not exercised.
- EF Core reported no model drift. A separate SDK probe used SET TRANSACTION READ ONLY, confirmed read-only status and rolled back. Existing Supabase history matched all three local migrations through AddApiHealthMonitoring, with zero pending or unknown migrations. LIMIT 0 projections checked 111 columns across 17 mapped tables with zero type differences. This does not verify every constraint, index or write path. Only the standalone probe compiler reported CS1702 for the Npgsql provider referencing EF Relational 10.0.0 against resolved 10.0.16. The probe succeeded. No application build warnings remain in the affected build.
- NuGet package list --vulnerable --include-transitive --no-restore reported no known vulnerabilities for any of the seven projects from configured sources. No package, migration, database record, UI or MAUI changes.
- Deferred to later verification are live Gemini and authorized indexing, browser and multi-user SignalR sessions, concurrent monitoring and persistence checks, full MAUI builds and device/offline checks, Docker builds, startup, TLS, health checks and deployment validation.


## 2026-12-15 Phase 8B — Web, AI and realtime verification

### Live results

- Confirmed the recorded Phase 8A total of 69 passed, 0 failed, 0 skipped. The suite was not rerun. Existing API (7048/5284) and Web (7086/5272) were already listening. HTTPS health and login returned 200, anonymous Projects returned 401. Kept those processes running to avoid duplicate workers. A normal Web rebuild and restart will pick up the UI changes.
- Supabase started with 7 approved documents and 7 legacy chunks. Matched the dataset by title and source URL, rechecked each missing pair under a transaction advisory lock and used DocumentIndexer with the configured Gemini embedding service. Committed 15 new document/chunk pairs. Final counts were 22 approved documents, 22 chunks, 22 finite nonzero embeddings, 0 missing pairs and 0 duplicate pairs. Preserved 7 untagged vectors of unknown provenance. The other 15 match the configured model. Legacy articles remain available by title.
- Live Semantic Kernel and RAG with a synthetic HTTP 503 produced a structured diagnostic with three citations. All three URLs matched approved documents. A separate suggestion request returned five GET ideas. No generated tests executed. This checks source membership, not the relevance of each citation or semantic ranking in isolation.
- Read-only Supabase aggregates showed both enabled endpoints checked within the preceding hour and 33 diagnostics linked through incidents to failed runs. No existing records were edited by the verification harness. The existing service continued normal monitoring.

### Isolated tests and fixes

- Chrome used the real Web app with synthetic REST fixtures, including the saved live Gemini output. Inspected 1440×940 and 390×844 layouts for Developer and Admin dashboards, projects and details, creation forms, endpoints, tester, cases, history, monitoring, incidents, diagnostics, assistant, knowledge, notifications, profile and admin sections. Also checked home, registration and missing-page views. Live login appearance was captured separately. Checked dark/light themes, mobile drawer and Escape, 12 chart points, search, session persistence across navigation, role restrictions, logout and protected redirect. No page-level horizontal overflow observed on the 25 authenticated views checked.
- The fixture tester displayed a failed 503 response. Assistant showed five guided responses including three links and five suggestions. Mark all as read changed the unread count from one to zero. The notification link opened Diagnostics.
- Isolated HTTPS with actual ApiTestingService, TestExecutionService, ApiHealthWorker and memory repositories passed HTTP 200, detected slow HTTP 200 and a timed 503, linked both incidents to queued diagnostic jobs and resolved both on successful retests. Four alerts recorded. A .NET SignalR client connected to the actual monitoring hub with a synthetic principal, reconnected after a forced disconnect and received two notifications.
- Initial fixture errors included incorrect report/settings payloads and a port mismatch. Corrected the harness and retested. Guarded Settings against non-object responses, added mobile labels to Reports and Test Cases, fixed singular knowledge counts and the repeated home title. Eight Developer page guards now match their API restrictions. Admin access to Projects was blocked in Chrome. Corrected Reports showed 48 labeled cells. Web and Shared built with zero warnings and errors.
- Screenshots in [docs/phase-8b](docs/phase-8b/) include [live login](docs/phase-8b/login.jpg), [desktop pages](docs/phase-8b/grid.jpg), [mobile pages](docs/phase-8b/gridm-.jpg), [assistant](docs/phase-8b/assistant-full.jpg) and [mobile reports](docs/phase-8b/m-admin-reports.jpg). Authenticated screenshots use fixture data.

### Pending

Real Developer/Admin sign-in and expiry, live authenticated CRUD, role edits, multi-user notification isolation and browser-to-live-hub reconnect remain unverified. No account credentials were supplied. Synthetic sessions and isolated worker tests do not establish those results. Device builds and Docker execution remain for Phase 8C. No migrations, package changes or MAUI configuration edits.


## 2026-12-15 Phase 8C — MAUI, SQLite and Docker verification

### Environment and builds

- Windows 11 Pro, C drive free space 4.86 GB before and 4.79 GB after checks. Installed Android workload 36.1.69 and maui-windows 10.0.20. No workload, package, project, MAUI path or database schema changes.
- Built StackMedicAI/StackMedicAI/StackMedicAI.csproj separately using dotnet build with --no-restore -m:1 and -f net10.0-windows10.0.19041.0, then -f net10.0-android. Both Debug builds succeeded with zero warnings and errors. C:\SMBuild\StackMedicAI\obj retained. The signed Android APK contains index.html, Blazor WebView JS, shared CSS and shell JS, and native SQLite for arm64-v8a and x86_64.
- The Phase 6 standalone Roslyn CS1701 concerned sqlite-net-pcl 1.11.285 referencing System.Runtime 8. Neither actual target reproduced it. Native SQLite ran successfully with the resolved Windows assemblies. No binding workaround, warning suppression or package change.

### Windows and offline results

- Registered the packaged Debug app for the current user using the existing Windows App Runtime 1.7. Initially registering the raw output alone produced an unreachable WebView at the internal address because the host page was absent. Staged 59 missing wwwroot assets using the generated StackMedicAI.build.appxrecipe source and package paths. Relaunch rendered the [Windows home screen](docs/phase-8c/windows-home.png). This was a local deployment correction. Use Visual Studio Deploy for Windows after a clean build so the recipe assets are staged. The app remains registered and running.
- Observed an authenticated Developer dashboard, shared dark UI, charts, offline read-only controls, stale-data warning and timestamp. Local HTTPS health returned 200. The Windows process connected to port 7048, returned online and displayed updated dashboard results. Read-only SQLite inspection confirmed five v6 cache envelopes. After refresh, the five stored timestamps spanned 20:22:04 to 20:22:20 PKT. The UI showed 20:22:04 for the oldest synchronized resource, up from 20:19:19. No credential values were inspected.
- An isolated .NET harness under the MAUI bin/Phase8C directory used the actual storage, token, session, API and sync services with temporary native SQLite, synthetic users, simulated HTTP and an in-memory SecureStorage substitute. All 15 checks passed covering five-resource refresh, ciphertext and AES-GCM substitution rejection, cached restore and timestamp, offline mutation denial, no offline traffic, account and backend isolation, expiry, admin exclusion, reconnect freshness, logout and 401 cleanup. An initial raw file read hit a sharing violation. The final check used SQLite queries. A direct low-level provider probe before initialization was invalid. The normal service path succeeded without manual initialization.
- Observed the authenticated session without recording the sign-in exchange or signing the user out. Native credential-store persistence across restart, live logout, broader authenticated navigation and device SignalR reconnect/event delivery were not independently verified. REST recovery alone cannot establish hub reconnection. Both installed Android SDKs reported no attached device via adb and the emulator listed no AVDs. Android startup and runtime checks remain pending.

### Docker

- Docker CLI, Compose executable and Docker service unavailable. No engine or tools installed. Parsed compose.yaml with existing PyYAML and checked target references, three loopback mappings, non-root runtime, dropped capabilities, environment-only secrets, build-context exclusions, JSON health and entrypoint commands, local COPY paths and Knowledge Base inputs (22 guides and 22 dataset entries).
- Static checks only. Docker Compose config, image builds, API/Web startup, HTTP probes, Supabase from the container, packaged Knowledge Base, Web key persistence and runtime secret isolation remain unverified. Use the Phase 7 commands on a Docker host with adequate disk and avoid running a second monitoring worker against Supabase.

## 2026-12-15 | Sapphire Glass and Midnight Royal

Resumed the interrupted performance and design pass after 8C. The earlier run had installed seven skills, implemented the query, transport and shared UI changes, and tested the database projection. Its final menu, avatar grid and composer edits still needed a build and a browser check. This run preserved those edits, added the sidebar avatar, synchronized the appearance buttons with the stored theme on load, wrapped long account names and fixed two request lifecycle issues. The nine solution projects remain in place. No migration, account change, credential change or Phase 8D work.

### Performance results

Final paired local run, in milliseconds. Preserved Phase8B and updated Sapphire Web binaries ran sequentially on the same machine with the same loopback fixture and a fresh Chrome profile each. Browser readiness required a new document and the expected heading. These are small samples. Shared static assets can reflect current source in development.

| Measurement | Phase8B | Sapphire |
| --- | ---: | ---: |
| Web process to HTTPS health | 2,708 | 2,684 |
| First / repeat login HTTP 200 | 632 / 17 | 506 / 56 |
| First Chrome login heading | 1,500 | 792 |
| Warm login heading, median of three | 365 | 165 |
| Restored dashboard heading | 306 | 272 |
| Dashboard chart from navigation start | 338 | 330 |
| Projects clicks, first / repeat | 125 / 39 | 182 / 45 |
| Dashboard clicks, first / repeat | 83 / 88 | 93 / 77 |

First browser login improved 47% and median warm login 55%. Both builds made one stats request and one unread request on dashboard reload. The updated fixture met the warm shell, navigation and chart targets. Click timings were mixed and repeat HTTP login was slower. A separate first pass measured 4,719 / 3,451 ms to health and 297 / 404 ms to the chart respectively. Machine load and warm caches affect these observations. The cold process is distinct from a warmed browser visit.

The previous read-only Supabase comparison used a single snapshot and matched every dashboard field for Developer, Admin and empty-owner cases. Warm Developer reads fell from 1,901 to 227 ms (88% less time) and Admin from 2,772 to 314 ms (89% less). Connection setup alone took 5,694 ms and is excluded. These are database measurements, not full page times.

- Replaced repeated dashboard round trips with one parameterized PostgreSQL statement. Scoped cache entries use generation checks, a 30-second lifetime and a second check after waiting for an active fill. Role checks still run and API GETs reuse their scoped connection.
- Pooled Web HTTP connections with cookies disabled on the transport. Concurrent matching page reads share in-flight tasks per circuit. Leaving the page cancels those reads, while same-page fragment changes keep them alive. Mutations clear shared reads. Public home and login can render before the circuit connects.
- Dashboard refreshes and unread-count events coalesce. The persistent alert component starts SignalR after first render and retries disconnected sessions. Monitoring selects enabled endpoints and requests latest results instead of full run history. History has debounced cancellable server filtering, stable ordering and ten-row pages. Notifications also use ten-row server pages. Several other tables still page or filter in memory.
- No production index changes. Large-volume query plans, peak queue throughput and live network reconnects remain unmeasured.

### Shared interface and browser evidence

Sapphire Glass defaults to white panels on ice blue. Midnight Royal uses navy surfaces with royal blue actions. Local preference loading runs before paint. Bounded blur has opaque fallbacks, reduced motion and reduced transparency rules. Local outline SVGs, chart colors, skeletons, responsive navigation, focus states and short transitions share the same stylesheet. Profile choices include initials, neutral, male and female. The browser stores display name and avatar under a backend and subject specific key. They do not sync to other devices or expose other users’ choices to administrators.

Chrome used synthetic accounts and isolated API responses. At 360, 390, 768, 1024, 1440 and 1920 CSS pixels the script reported no page overflow, missing headings or fallback glyphs. Both themes covered login, Developer and Admin dashboards, profile, tester, assistant and user management. Additional checks covered registration, projects, endpoints, history, cases, monitoring, incidents, diagnostics, knowledge, inbox and Admin sections. These additional views were sampled in one theme each. Project filtering reached its empty state in 99 ms. Knowledge search, unread update, assistant reply, drawer opening, session restoration, logout and both role denials were observed. A fixed 330 ms probe initially missed the avatar. Reload confirmed the chosen SVG, pressed dark theme button and sidebar avatar. Admin showed separate initials. An explicit wait in the paired rerun measured 63 ms from Save to confirmation and both avatar updates. [Saved profile](docs/sapphire/saved-avatar.jpg).

Screenshots use fixture data. [Light dashboard](docs/sapphire/overview-light-1440.jpg) · [Dark dashboard](docs/sapphire/overview-dark-1440.jpg) · [Light mobile](docs/sapphire/overview-light-390.jpg) · [Dark mobile](docs/sapphire/overview-dark-390.jpg) · [Account menu](docs/sapphire/menu.jpg) · [Profile](docs/sapphire/preferences-dark-1440.jpg) · [Mobile tester](docs/sapphire/tester-light-390.jpg) · [Admin](docs/sapphire/adminPanel-dark-390.jpg).

### Verification and file scope

- Targeted Web build with existing packages passed with zero warnings or errors. Node syntax check passed. The earlier API and Tests build was reused. The isolated .NET 10 suite passed 69/69, zero skipped.
- Separate configured-port smoke checks used a temporary process key and an isolated database address. API HTTPS 7048 and Web HTTPS 7086 returned health 200. Anonymous projects, history page, notifications page and dashboard requests all returned 401. First and repeat API health took 54 and 2 ms. Anonymous projects took 102 and 4 ms. Web login returned 200 in 91 and 12 ms. These checks measure routing and authorization only.
- Verified installed OpenAI skills aspnet-core and playwright, plus dotnet/skills plan-ui-change, author-component, fetch-and-send-data, optimizing-ef-core-queries and analyzing-dotnet-performance. No duplicate installs. The Playwright CLI/runtime was unavailable, so the existing headless Chrome DevTools harness performed verification. No browser downloads or new dependencies.
- Main backend files include API Program.cs, TestingController.cs and NotificationsController.cs, Application HistoryPage.cs, NotificationPage.cs, dashboard/project/endpoint/incident services and repository interfaces, Infrastructure DashboardReader.cs, project/endpoint/incident repositories and ApiHealthWorker.cs.
- Client files include Web Program.cs and Components/App.razor, MAUI wwwroot/index.html, shared wwwroot/shell.js and css/stackmedic.css, ApiClient, SharedRegistration, SignalRService, testing/notification services and ProfilePreferences. Shared Layout changes include MainLayout, AlertLink, AccountIdentity, Avatar, Brand, Glyph, ThemeButton, SideLinks, LiveBadge, SignOut, ConfirmAction, StatusPill and PageBar. Page edits span Auth, Developer and Admin including dashboard charts, profile, request/response editors, history, monitoring, diagnostics, assistant, knowledge and user management.
- Limitations include no new live authenticated Supabase writes, real test executions, Gemini calls or end-to-end SignalR event tests. No native MAUI or Docker rerun, full assistive technology audit or exhaustive form validation in this pass. The screenshots and timings do not establish production latency or live service correctness.

## 2026-12-16 Phase 8D recovery

Found nine solution projects, 5,638,307,840 bytes free on C and no StackMedic processes at first check. The stale Debug binary contained only 41 tests. Rebuilt and tested with the Sapphire output directory and existing packages. All 69 passed in 5 seconds, zero failed or skipped. Counts are not additive. Reviewed section 15 of the adjacent StackMedic AI.docx and retained the Phase 8B live AI evidence without re-indexing.

Recovered API startup by removing a trailing codex suffix outside the JSON document in appsettings.Development.json. All four API/Web settings files parsed. Web and Shared build passed with zero warnings or errors. Changed shared inbox spacing and scrollbar styles, added a stacked-pulse SVG favicon, aligned manifest branding and MAUI title. Chrome fixture screenshots in [docs/final](docs/final/) cover 390, 768 and 1440 pixels. No horizontal overflow or alert elements on the four sampled pages. Favicon returned 200 and Midnight Royal persisted across navigation.

First and second launch to HTTPS health in milliseconds were API 3860 / 3027 and Web 3095 / 3401. Chrome fixture sign-in to cards took 2954 ms. Supabase returned 22 approved documents. Two successful connection opens took 8666 and 21249 ms with query times of 1305, 1092, 356, 350 and 1525, 418, 393, 1225 ms. Intermittent EOF, IO and timeout failures also occurred. First live registration returned HTTP 400 in 32905 ms.

After the interruption, neither port had a listener. A fresh read-only check found zero accounts for the two failed registration attempts. Database open took 3278 ms and four approved-document counts took 451, 220, 217 and 217 ms. README setup and the 14-image fixture gallery are complete.

Live run with process-only pooling capped at five connections passed Developer and Admin login, role denial, ownership denial, project and endpoint CRUD, 503 failure, 200 recovery, inbox read-all and dashboard reads. Two real Developer hub clients observed owner-only events both before and after a deliberate owner reconnect. Temporary data cleanup committed for three users, four role links, one remaining project and endpoint, two runs, one incident, one report and two notifications. [Live mobile inbox](docs/live-check/notifications-390.jpg). No Gemini key supplied to the test process. AuthController now reuses a connection across Identity operations within each valid relational action.

### Phase 8D final evidence

- An intermediate regression run caught MVC treating the filter as an action. Explicit interface implementation fixed it. Final Sapphire suite passed 69, failed 0, skipped 0 in 5 seconds. API and Web builds each finished with zero warnings and errors.
- Live pooled Chrome sign-in to cards took 3871 ms. Projects, inbox, profile and inbox revisit headings took 645, 2622, 1165 and 664 ms. Dashboard API reads took 993, 1254 and 405 ms. [Performance report](docs/PERFORMANCE_REPORT.md) compares earlier baselines and distinguishes fixtures.
- After the last interruption the scoped cleanup found no remaining user. Final original-settings check passed registration in 15773 ms, login in 2933 ms, wrong-password 401 in 3496 ms and dashboard 200 in 3013 ms. Cleanup committed for the final temporary user and role link. Connection latency remains variable. No permanent pool override.
- [README](README.md), [architecture](docs/ARCHITECTURE.md), [database and ERD](docs/DATABASE.md), [API](docs/API_REFERENCE.md), [AI and RAG](docs/AI_RAG.md), [testing](docs/TESTING_REPORT.md), [deployment](docs/DEPLOYMENT.md), [demo](docs/DEMO_GUIDE.md), [features and gallery](docs/PROJECT_FEATURES.md) and [requirements](docs/REQUIREMENTS_CHECKLIST.md) complete the documentation alongside the performance report. Screenshots include 14 [live](docs/live-check/) and 14 [fixture](docs/final/) captures.
- All ten mandatory technologies in section 15 have implementation evidence. The separate grading PDF was unavailable beside the proposal. Reused Phase 8B Gemini evidence and Phase 8C native builds, Windows offline observations and 15 isolated SQLite checks. No new native package, Android device or AVD, Docker runtime or native SecureStorage restart verification. Automatic SignalR recovery under real network loss remains unverified. Full cross-platform submission readiness is unconfirmed.


## Private GitHub publication preparation

Confirmed nine solution projects. Created an independent project repository on main. Local backups and the unreferenced empty Shared scaffold remain on disk. Publication and remote verification are pending. No builds, tests or services were run. Android runtime, Docker execution and installation, native SecureStorage persistence, automatic SignalR recovery and final regression and build verification remain deferred.

Reviewed the candidate files, all 61 documentation captures, template configuration and local links. The project repository has no prior commits. The enclosing unrelated repository was left untouched. Flagged values were local test fixtures, UI labels and a SecureStorage lookup name. Prepared README, contributing guidelines, security reporting guidance and changelog. GitHub CLI browser authorization is pending. No remote publication has been verified.

### GitHub publication verified

Authenticated as noormalik33 and published the reviewed snapshot to [StackMedicAI](https://github.com/noormalik33/StackMedic_AI) on main. GitHub confirmed private visibility, main as default, and initial commit c4d2d227ad01307d965566e757ae59225c947806. The remote tree matched the reviewed local tree with 492 files, nine projects and 5,472,177 bytes of file content. It includes the Dockerfile, Compose configuration and safe template. No excluded backups or detected live secrets were in that snapshot.

GitHub returned rendered README HTML with 18 image tags, the logo, Windows capture, database link and Mermaid source. Relative targets resolved in the matching tree. Browser-side diagram rendering and image display were not visually verified on GitHub. All previously deferred verification tasks remain open.

## Final stabilization

Started from clean main at a5448a8 with the approved origin. Initial free space 8.36 GiB. .NET SDK 10.0.401, Android 36.1.69 and MAUI Windows 10.0.20 workloads present. Both SDK platform tools listed zero devices and no AVD was listed. WSL 2.6.1 defaults to version 2. Hypervisor present, Docker CLI and standard Desktop installation absent. No system changes made.
API and Web already running on trusted localhost HTTPS returned 200 from both health routes. Left existing processes intact. Tests (including API, Infrastructure, Application and Domain), Web (including Shared) and DemoAPI built in Sapphire outputs with zero warnings or errors.
Native Debug build passed for net10.0-windows10.0.19041.0 using existing paths and cached dependencies. Runtime checks tracked separately.
Native Debug build passed for net10.0-android using existing paths and cached dependencies. Runtime checks tracked separately.
Read-only Supabase query confirmed all three migration IDs, 22 approved documents and 22 chunks. Connection requires TLS. Gemini key present, value never printed. No inference or schema changes.
The transitive NuGet vulnerability query reported no vulnerable packages in any of the nine projects against the configured sources.
Isolated Chrome over trusted HTTPS showed the disconnect modal when DevTools offline mode and a loopback TCP interruption cut the browser circuit. A 200 recovery followed the 503 while disconnected. After 23.73 seconds offline the modal closed automatically 5.42 seconds after restoration. Unread count changed from 2 to 3 and matched REST. Other Developer had 0. Inbox showed incident and recovery. Logout returned to login.
Windows MAUI passed packaged sign-in and full process restoration for two disposable Developers. Each profile matched its own account and excluded the other. Both logouts returned to login. A further process restart remained signed out. Direct standalone EXE activation lacked package registration. Used existing package identity without reinstalling.
Real shared SignalR client reconnected 7.46 seconds after reopening an interrupted loopback TCP transport. Two authenticated Developers connected. Owner received three distinct notification IDs and two completions for the 503 and 200 runs. Unread delta was three. Other client received zero. Explicit disconnect produced redundant Disconnected state callbacks, separate from notification events.
Windows MAUI displayed the test project during an app-only transport outage, hid Run API test and regained the six-unread badge in 14.41 seconds. Project visible again online. Signed out and restored the original HTTPS endpoint. Regression suite passed 69 of 69 in 9 seconds with zero skipped. Static Compose parsing confirmed three loopback services, matching build stages, dropped capabilities, non-root runtime declaration, health check and empty secret placeholders.
The scoped inbox contained two Failure, two Recovery and two DiagnosticReady records. Second Developer unread count remained zero. Fixed redundant shutdown state events in SignalRService. Repeated live TCP loss after the fix restored the connection in 7.90 seconds with one refresh. Two disconnect calls and disposal produced only one Disconnected callback.
Final affected builds passed with zero warnings or errors. The same 69 tests passed again in 15 seconds, zero failed or skipped. Retired only the two temporary users, role links, six alerts and their controlled project with dependent test data. The active Windows session was rejected on the next protected action and returned to login.

### Final verification checkpoint

The invalidated Windows session stayed signed out after restart. A read-only SQLite count found zero cache entries. The approved remote is now public under StackMedic_AI. Both previously approved backup directories were removed before this stage.

Android runtime, screenshots and Android SecureStorage are blocked by missing hardware or AVD. The signed APK built successfully. Docker installation was not authorized and no engine was available. Storage fell to roughly 4.3 GiB free. No system settings or dependencies were changed. Physical network handoffs, elapsed token expiry and the missing university grading PDF remain limitations. See the [final report](docs/TESTING_REPORT.md#final-stabilization).
