<p align="center"><img src="StackMedicAI/StackMedicAI.Shared/wwwroot/stackmedic.svg" width="86" alt="StackMedicAI stacked pulse logo"></p>
<h1 align="center">StackMedicAI</h1>
<p align="center"><strong>StackMedicAI — AI-Powered API Observability, Intelligent Diagnostics and Automated Health Monitoring Platform.</strong></p>
<p align="center">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4">
  <img alt="Blazor and MAUI" src="https://img.shields.io/badge/Blazor-MAUI-1959CF">
  <img alt="Supabase PostgreSQL" src="https://img.shields.io/badge/Supabase-PostgreSQL-14765A">
  <img alt="Semantic Kernel 1.82.0" src="https://img.shields.io/badge/Semantic_Kernel-1.82.0-334155">
  <img alt="Gemini and RAG" src="https://img.shields.io/badge/Gemini-RAG-1767B3">
</p>
<p align="center">University final project by <a href="https://github.com/noormalik33">Noor Malik</a></p>

![Live Developer dashboard showing two runs and a recovered API](docs/live-check/dashboard-1440.jpg)

*Live Chrome session with a temporary Supabase account. A failed check and its successful retest leave a visible history even after recovery.*

## Contents

[Overview](#overview) · [Features](#features) · [Showcase](#showcase) · [Architecture](#architecture) · [Setup](#setup) · [Evidence](#evidence) · [Limitations](#limitations) · [Documentation](#documentation) · [Author](#author)

## Overview

An endpoint can return HTTP 200 by the time a developer opens an alert. What failed earlier, how long did it take, and what changed? StackMedicAI keeps the failed request, incident, diagnostic report and recovery in the same workspace.

Developers can reproduce a failure against an approved target, compare runs and check an AI explanation against its sources. Administrators can review activity across projects and decide which knowledge enters retrieval. The project brings these workflows to a responsive Blazor Web app and shared Windows and Android MAUI clients. [Runtime evidence](#evidence) varies by platform.

## Features

| Workflow | What the user can do |
|---|---|
| Developer dashboard | Review owned projects, endpoint health, success rates, response times and recent activity. |
| Admin dashboard | Inspect system totals, filter users, manage roles, review reports and oversee projects and knowledge. |
| Projects and endpoints | Group endpoints by project, specify expected status, timeout and latency threshold, and enable periodic checks. |
| API Testing Engine | Run controlled GET requests, inspect timing and response summaries, review saved Test Cases and compare filtered, paginated Test History. |
| Monitoring and incidents | Follow scheduled checks, inspect a failed run, investigate the incident and track manual resolution or recovery on a passing retest. |
| AI Diagnostics | Follow queued report status, review cited evidence and retry eligible jobs. The Gemini AI Assistant suggests follow-up tests for human review. |
| Knowledge Base | Preview approved documents. Admins manage content and indexing for retrieval-augmented generation (RAG). |
| Notifications | Receive SignalR updates, follow inbox links and mark individual alerts or the entire inbox as read. |
| Personal workspace | Choose initials or an avatar, save a device-local display name and switch between Sapphire Glass and Midnight Royal. The responsive layout supports reduced motion and transparency. |
| Native offline access | Read encrypted SQLite snapshots while disconnected. Writes, HTTP execution and Gemini requests require connectivity. |

## Showcase

**Live Web** · Sapphire Glass is the default. Midnight Royal is the saved dark theme. The captures below use real API responses and a disposable account that was subsequently removed.

| Sign-in | Midnight Royal · failure and recovery |
|---|---|
| ![Sign-in page](docs/live-check/login.jpg) | ![Dark notifications inbox](docs/live-check/inbox-dark.jpg) |

<p align="center">
<img src="docs/live-check/dashboard-390.jpg" width="29%" alt="Mobile Web dashboard">
<img src="docs/live-check/projects-390.jpg" width="29%" alt="Mobile Web project list">
<img src="docs/live-check/notifications-390.jpg" width="29%" alt="Mobile Web recovery alert">
</p>

**Isolated browser fixtures** · Synthetic data illustrates the Admin and Developer interfaces. Earlier captures retain their original styling.

| Admin overview | API Testing Workspace |
|---|---|
| ![Admin dashboard](docs/sapphire/adminPanel-dark-1440.jpg) | ![GET request workspace](docs/sapphire/tester-light-1440.jpg) |
| **AI Assistant** | **Profile and avatar choices** |
| ![Assistant conversation](docs/phase-8b/assistant-full.jpg) | ![Avatar picker](docs/final/profile-1440.jpg) |

<details>
<summary>Explore endpoints, AI Diagnostics, incidents, Knowledge Base and monitoring</summary>

Open the [full desktop grid](docs/phase-8b/grid.jpg) to inspect individual screens. Row three shows diagnostics and endpoints. Row four starts with incidents, knowledge and monitoring. The last row follows a project through registration, cases and history.

![Earlier browser fixtures across 25 views](docs/phase-8b/grid.jpg)

</details>

**Windows MAUI runtime** · The earlier native build opened this home screen. The mobile views above are browser captures. Android runtime verification remains open.

<img src="docs/phase-8c/windows-home.png" width="720" alt="Windows MAUI home with sign-in and registration options">

## Architecture

```mermaid
flowchart LR
  B[Browser] --> W[Blazor Web]
  W --> S[Shared Razor UI and clients]
  M[Windows and Android MAUI] --> S
  M --> L[(SQLite and SecureStorage)]
  S -->|HTTPS and JWT| A[ASP.NET Core API]
  A -->|SignalR| S
  A --> U[Application workflows]
  U --> D[Domain]
  U -->|Interfaces| I[Infrastructure]
  I --> P[(Supabase PostgreSQL)]
  I -->|Controlled GET| E[DemoAPI or approved target]
  I --> Q[Monitoring and diagnostic workers]
  Q --> P
  Q --> R[Retrieval and Semantic Kernel]
  R --> G[Gemini]
```

### Solution map

[StackMedicAI.slnx](StackMedicAI.slnx) groups nine projects. The diagram shows runtime interactions. Project references point inward through application contracts.

| Project path | Responsibility |
|---|---|
| [StackMedicAI.Domain](StackMedicAI.Domain/) | Entities, enums and lifecycle state |
| [StackMedicAI.Application](StackMedicAI.Application/) | Use cases, DTOs, validation and service interfaces |
| [StackMedicAI.Infrastructure](StackMedicAI.Infrastructure/) | Identity, EF Core migrations, HTTP execution, caching, queues, AI and retrieval |
| [StackMedicAI.API](StackMedicAI.API/) | REST controllers, bearer validation, dependency registration and monitoring hub |
| [StackMedicAI/StackMedicAI.Shared](StackMedicAI/StackMedicAI.Shared/) | Razor screens, themes, reusable components and API clients |
| [StackMedicAI/StackMedicAI.Web](StackMedicAI/StackMedicAI.Web/) | Server-side Blazor circuits, authentication and browser assets |
| [StackMedicAI/StackMedicAI](StackMedicAI/StackMedicAI/) | MAUI Blazor Hybrid host, connectivity and local sync |
| [StackMedicAI.DemoAPI](StackMedicAI.DemoAPI/) | Controlled HTTP responses for demonstrations |
| [StackMedicAI.Tests](StackMedicAI.Tests/) | Unit and integration coverage |

### Technology versions

| Layer | Declared targets and packages |
|---|---|
| Runtime and UI | .NET 10, ASP.NET Core 10, Blazor Web 10, MAUI workload targeting Android and Windows 10.0.19041.0 |
| Identity and events | JwtBearer 10.0.0, Identity EF Core 10.0.16, SignalR Client 10.0.13 |
| Data | Supabase PostgreSQL, EF Core 10.0.16, Npgsql EF provider 10.0.0, sqlite-net-pcl 1.11.285 |
| Intelligence | Semantic Kernel 1.82.0, Google connector 1.82.0-alpha, configurable Gemini and embedding models |
| Verification and packaging | xUnit 2.9.3, Microsoft.NET.Test.Sdk 17.14.1, multi-stage Dockerfile and Compose |

### Request and data flows

1. **Identity and ownership.** Identity checks credentials. The API signs a JWT and validates issuer, audience, lifetime, subject and role on protected requests. Web uses secure cookies and server-side API calls. Role policies gate Admin operations. Developer queries scope records to the authenticated owner.
2. **Persistence.** Identity shares PostgreSQL with projects, endpoints, runs, cases and incidents. A report links back to its incident. Notifications belong to recipients. Knowledge documents own chunks with embedding data. See the [logical ERD](docs/DATABASE.md).
3. **Detection and delivery.** A worker selects enabled endpoints due for a check. Failure records an incident and can queue diagnosis. A passing retest can recover the incident. The authenticated `/hubs/monitoring` hub delivers events to the intended user. Stored notifications remain available in the inbox.
4. **Grounded analysis.** The indexer chunks approved content and generates embeddings. Retrieval combines text evidence with compatible vectors. Semantic Kernel coordinates Gemini generation against sanitized run context. Reports retain source references for review. Suggestions never execute automatically.
5. **Performance and offline state.** Scoped dashboard aggregates use a short-lived memory cache with invalidation. Paged history limits transfer. Background queues move diagnosis out of the request path. MAUI isolates encrypted SQLite data by account and backend, with credentials and key material in SecureStorage. Sync refreshes snapshots online.

## Setup

### 1. Clone and restore

Use an authorized GitHub account. On Windows, install the .NET 10 SDK if missing. For native work, use Visual Studio with .NET MAUI, the Windows SDK and Android SDK, JDK and a device or emulator. Run only the installation steps you need.

```powershell
winget install --id Microsoft.DotNet.SDK.10 --exact
git clone https://github.com/noormalik33/StackMedic_AI.git
cd StackMedic_AI
dotnet dev-certs https --trust
dotnet restore StackMedicAI.API
dotnet restore StackMedicAI/StackMedicAI.Web
dotnet restore StackMedicAI.DemoAPI
dotnet restore StackMedicAI.Tests
```

### 2. Connect the API

Use an isolated Supabase PostgreSQL project and an Npgsql connection string with TLS. In **Manage User Secrets** for `StackMedicAI.API`, merge these keys into the local secret store. Replace every placeholder privately. Keep existing values on configured machines.

```json
{
  "ConnectionStrings:DefaultConnection": "<Supabase Npgsql connection string>",
  "Jwt:Key": "<random signing key of at least 32 bytes>",
  "AI:ApiKey": "<Gemini API key>",
  "AI:ModelId": "<generation model ID>",
  "AI:EmbeddingModel": "<compatible embedding model ID>"
}
```

For **a new empty development database only**, initialize the schema and roles once. Skip this step on an existing database. Review the [migration notes](docs/DATABASE.md) and [knowledge indexing guidance](docs/AI_RAG.md) before changing stored data.

```powershell
dotnet run --project StackMedicAI.API --launch-profile https -- --init-db
```

### 3. Start the services

Run each line in a separate terminal from the repository root. Keep one API worker per development database.

```powershell
dotnet run --project StackMedicAI.API --launch-profile https --no-restore
dotnet run --project StackMedicAI/StackMedicAI.Web --launch-profile https --no-restore
dotnet run --project StackMedicAI.DemoAPI --launch-profile https --no-restore
```

Check [API health](https://localhost:7048/health), open [Web](https://localhost:7086/) and register a Developer. Sign-in exercises database access. Use an authorized Admin for oversight. The DemoAPI HTTPS origin is `https://localhost:7038`. Follow the [demo guide](docs/DEMO_GUIDE.md) for controlled failure and recovery.

### 4. Optional native clients

Use a short checkout path on Windows and ensure the intermediate directory configured in [Directory.Build.props](StackMedicAI/StackMedicAI/Directory.Build.props) is writable. Restore workloads once, then choose the appropriate run command.

```powershell
$client = 'StackMedicAI/StackMedicAI/StackMedicAI.csproj'
dotnet workload restore $client
dotnet restore $client
dotnet build $client -t:Run -f net10.0-windows10.0.19041.0 -m:1
dotnet build $client -t:Run -f net10.0-android -m:1
```

Select a reachable API address in the signed-out connection settings. The emulator host alias is `10.0.2.2`. Use a trusted certificate valid for the chosen host. Device localhost points to the device itself.

### 5. Automated tests

Use the dedicated output path from the [testing report](docs/TESTING_REPORT.md) to avoid stale Debug assemblies.

```powershell
dotnet test StackMedicAI.Tests --no-restore -p:OutputPath=bin/Sapphire/
```

### 6. Optional Compose deployment

With Docker and Compose installed, copy the [template](.env.example) only if needed. Populate the private file before validation. Stop any other API monitoring the same database.

```powershell
if (!(Test-Path .env)) { Copy-Item .env.example .env }
# Supply private runtime values in .env before continuing
docker compose --profile demo config --quiet
docker compose --profile demo up -d --build
docker compose --profile demo ps
docker compose --profile demo stop
```

[Compose](compose.yaml) binds Web, API and optional DemoAPI to loopback ports 8080, 8081 and 8082. Terminate HTTPS at a trusted proxy, forward WebSocket upgrades and persist data protection keys. See [deployment](docs/DEPLOYMENT.md) for health checks and caveats.

## Evidence

The table records historical phase results. The [final verification](docs/TESTING_REPORT.md#final-stabilization) covers the later builds, 69 passing tests, Windows session restoration and recovery after interrupted connections.

| Evidence | Recorded observation |
|---|---|
| Phase 8D | 69 of 69 xUnit tests passed in 5 seconds, zero skipped. API and Web builds each reported zero errors and warnings. |
| Live workflow | Developer and Admin login, role and ownership denial, project and endpoint CRUD, HTTP 503 followed by 200, inbox updates and owner-only events across a deliberate hub reconnect. |
| Browser | Chrome fixtures at 390, 768 and 1440 pixels showed no horizontal overflow on four sampled pages. Live captures used a temporary Supabase account. |
| Timings | With a temporary five-connection pool, Chrome sign-in to cards took 3,871 ms. Dashboard reads took 993, 1,254 and 405 ms. Original settings produced a 2,933 ms login and 3,013 ms dashboard request. Database latency varied and earlier attempts timed out. |
| Data and AI | Three migrations matched and 111 columns showed zero type mismatches. Phase 8B recorded 22 approved documents and 22 chunks. Gemini returned three approved links for synthetic 503 evidence. Citation quality was unscored. |
| Phase 8C | Windows and Android Debug builds passed. Windows displayed cached results and refreshed online. All 15 isolated SQLite checks passed with a SecureStorage substitute. These checks are separate from xUnit totals. |

## Limitations

- Android device execution and Docker deployment remain unverified. Windows persistence and automatic recovery were exercised on the development machine. Physical network handoffs remain untested.
- Windows verification used an existing package registration and previously staged Web assets. A clean installation on another machine remains unverified. Browser offline caching of API results is outside the current design.
- Process-local queues, caches and worker guards need coordination before multi-instance use. Sustained load and a live scheduled monitoring cycle remain unverified. Seven legacy embeddings have unknown provenance.
- The separate university grading PDF was unavailable. The checklist reflects available project materials. Production readiness and complete cross-platform validation remain open.

## Documentation

| Topic | References |
|---|---|
| Design | [Architecture](docs/ARCHITECTURE.md) · [Database and ERD](docs/DATABASE.md) · [API reference](docs/API_REFERENCE.md) · [AI and RAG](docs/AI_RAG.md) |
| Operation | [Deployment](docs/DEPLOYMENT.md) · [Demo guide](docs/DEMO_GUIDE.md) · [Features and galleries](docs/PROJECT_FEATURES.md) |
| Review | [Testing report](docs/TESTING_REPORT.md) · [Performance report](docs/PERFORMANCE_REPORT.md) · [Requirements checklist](docs/REQUIREMENTS_CHECKLIST.md) · [Project progress](PROJECT_PROGRESS.md) |
| Collaboration | [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md) · [Changelog](CHANGELOG.md) |

## Author

**Noor Malik** · [github.com/noormalik33](https://github.com/noormalik33)
