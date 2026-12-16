# Testing report · 16 December 2026

## Scope and reproduction

Use the [README](../README.md) setup and run the following from the solution root. Output directories matter. The old default Debug assembly contained only 41 tests.

```powershell
dotnet test StackMedicAI.Tests --no-restore -p:OutputPath=bin/Sapphire/
dotnet build StackMedicAI/StackMedicAI.Web --no-restore -p:OutputPath=bin/Sapphire/
```

The first current-source run passed all 69 xUnit tests in 5 seconds. Web and Shared built with zero warnings and errors. See the final regression entry below for the result after the authentication optimization. Manual validations, browser checks and prior isolated probes are excluded from xUnit totals.

## Final regression

The first connection-reuse implementation exposed the filter method to MVC action discovery. HealthAndProtectedRoute caught the routing failure. Making the filter an explicit IAsyncActionFilter implementation fixed discovery. The final suite passed 69 of 69 in 5 seconds, zero failed and zero skipped. The final API build reported zero warnings and zero errors. No assertions changed. The full live workflow below preceded the filter change.

## Live HTTPS and Supabase

The local Development hosts used existing User Secrets, a temporary five-connection pool and a monitoring poll interval longer than the run. The AI key was blank in the verification process. No database reset, migrations or role edits to existing users were performed.

| Workflow | Observed result |
|---|---|
| Service startup | API 7048 and Web 7086 returned healthy. Web login 200 and anonymous projects 401 |
| Identity | Unknown login 401. Registered three disposable Developers, promoted one via the existing CLI and logged in to all three |
| Role isolation | Developer denied Admin users, Admin denied Developer projects, both 403 |
| Admin | Dashboard, users, knowledge and settings returned 200. No existing account was edited |
| Ownership | Second Developer received 403 for first Developer's project |
| Project CRUD | 201 create, 200 update and read with changed name, 204 delete and 404 after delete |
| Endpoint CRUD | 200 create, update and filtered list, 204 delete |
| Tester and incidents | Ran allowlisted HTTP 503 with expected 200. Observed failed result and incident. Changed target to HTTP 200, observed passing retest and recovery |
| Workspace reads | Dashboard, cases, paged history, monitoring health, incidents, diagnostics, paged notifications and approved knowledge returned 200. These checks establish route availability, not every field or write flow |
| Notifications | Mark-all returned 204. Chrome showed both failure and recovery messages with zero unread |
| SignalR | Two authenticated .NET clients used the actual monitoring hub. Owner saw NotificationReceived and ApiTestCompleted on failure, disconnected and established a new connection, then received both events on recovery. The other Developer received neither pair during the observation windows |

A deliberate client reconnect proves delivery on a new live connection. Phase 8B separately forced automatic reconnect using a synthetic identity and the real hub. The later scoped interruption checks are recorded below. Physical-device delivery remains unverified.

The first two unsuccessful registrations left no matching accounts. For the successful workflow, the probe selected generated test emails and the exact synthetic full name. Its cleanup transaction committed for three accounts, four role links, two alerts, one diagnostic, one incident, two runs and the remaining project and endpoint. The first CRUD pair had already been deleted by the API.

## Final authentication check

After the filter correction, the interrupted verification account was absent. A fresh temporary registration and login both returned 200 with the original unpooled settings. A wrong password returned 401 and the valid token returned 200 for dashboard statistics. Cleanup committed for the single new user and its role link.

## Browser evidence

The available Chrome DevTools harness checked the real Web host at 390, 768 and 1440 CSS pixels. Both fixture and live runs sampled the dashboard, projects, notifications and profile. No positive horizontal overflow or alert elements were observed. The favicon returned 200. Sapphire Glass loaded first and Midnight Royal persisted after navigation. [Live dashboard](live-check/dashboard-1440.jpg) · [Live tablet projects](live-check/projects-768.jpg) · [Live mobile inbox](live-check/notifications-390.jpg) · [Dark profile](live-check/profile-1440.jpg).

Earlier Sapphire checks also covered 360, 1024 and 1920 widths, SVG fallback detection, avatar persistence, Admin and Developer navigation, forms, logout and access restrictions with synthetic responses. Profile provides initials plus neutral, male and female SVG options. The saved-avatar check exercised one choice. CSS review covers glass surfaces, transitions and motion/transparency fallbacks. No exhaustive accessibility or avatar-by-device matrix is claimed.

## Regression and security

The suite covers authentication boundaries, owner scoping, role restrictions, unsafe destinations, metadata redaction, caching, queues and incident lifecycle. Earlier fixes masked quoted and malformed sensitive JSON, cookies, bearer values and API-key variants. The HTTP tester restricts destinations, disables redirect following and avoids shared cookies. Dashboard reads still revalidate roles. A prior read-only schema check found three matching migrations and zero type mismatches across 111 columns. See [database notes](DATABASE.md).

Phase 8B verified live Gemini, Semantic Kernel and RAG with approved citations. The current run confirmed 22 approved documents. No duplicate indexing or new live AI generation was requested. A diagnostics endpoint response alone does not validate new AI output. See [AI evidence](AI_RAG.md).

## Native and deployment boundaries

- Phase 8C Debug builds succeeded on Windows and Android with zero warnings or errors. The prior Windows package needed 59 Web assets staged from the app recipe. The observed client displayed authenticated cached results, offline controls and refreshed online. The later native builds reused existing paths and staged assets.
- The 15 isolated SQLite checks passed using the real storage services and a SecureStorage substitute. Windows restart and sign-out were subsequently checked below. Android remains open.
- The installed Android SDK reported no attached device. The earlier emulator query found no AVD. The signed APK was inspected previously. No Android runtime result is claimed.
- No Docker CLI or standard Docker Desktop executable was available. Previous static checks covered Compose structure, loopback bindings, non-root configuration, build inputs and health commands. Container builds, startup, reverse proxy and persistence remain unverified.
- Existing authenticated user sessions were not reused. No destructive tests, migration changes, package installations or device installations were required. No sustained load, token-expiry wait or live scheduled monitoring cycle was attempted.

## Final stabilization

### Build and regression

All nine projects built with cached dependencies using .NET SDK 10.0.401. The test project built the API, Infrastructure, Application and Domain. Web built Shared. DemoAPI and the two MAUI targets built separately. Each build reported zero warnings and errors. After the shared-client change, Web, Shared, Windows and Android built again. The final Sapphire run passed 69 tests in 15 seconds, with zero failed or skipped. The earlier run took 9 seconds. These runs cover the same tests.

The suite includes destination validation, redaction, ownership, caching, incident deduplication, background work and retrieval. The shared UI assembly had a separate live probe. The transitive NuGet check reported no known vulnerable packages for any project against the configured sources. A read-only Supabase check matched the three migration identifiers and returned 22 approved documents and 22 chunks. The earlier column comparison and Phase 8B citation checks remain the evidence for schema detail and Gemini output quality.

### Sessions and recovery

Both existing HTTPS health endpoints returned 200. Two temporary Developers used the existing database. These tests interrupted selected connections without changing system network settings or bypassing certificate checks.

- **Chrome.** Browser offline mode plus a cut to the loopback transport interrupted the Blazor circuit. The reconnect dialog appeared. A controlled 503 had produced two unread items. A 200 recovery occurred while disconnected. After automatic recovery the badge and REST count both showed three, and the inbox showed incident and recovery. Logout returned to sign-in.
- **Monitoring hub.** The compiled shared client used authenticated connections for both users. Cutting the owner transport triggered Reconnecting and then Connected without a manual reconnect. The next failure and recovery produced two test completions and three unique notification deliveries for the owner. The second client received none. Across both sequences the inbox contained two each of Failure, DiagnosticReady and Recovery.
- **Shutdown correction.** Explicit disconnect and the transport close handler both published Disconnected. The handler now ignores detached connections and repeated shutdown is a no-op. A second live interruption restored the connection with one refresh. Two disconnect calls followed by disposal produced a single Disconnected event.
- **Windows MAUI.** Each Developer signed in, reached the dashboard and restored the correct profile after a complete process restart. Neither profile showed the other identity. Both signed out. A further restart remained signed out. During a separate API interruption the app showed a cached project and hid the run action. The badge and project returned online. The original backend address was restored. After retiring the disposable accounts, the next protected action invalidated the active session. Another restart stayed signed out and a read-only SQLite count found zero cache entries. Token expiry by elapsed time was not tested.

See [recovery measurements](PERFORMANCE_REPORT.md#recovery-timings). These checks cover application traffic through a local relay. They do not cover physical network handoffs. The Windows check used package identity and existing staged assets. Android had no connected device or configured emulator. No Android screenshots or runtime evidence were obtained. Docker was unavailable. Static inspection verified matching build stages, loopback ports, dropped capabilities, a non-root user declaration, health checks and empty credential placeholders. Image builds, container logs, service communication and shutdown still require an engine.
