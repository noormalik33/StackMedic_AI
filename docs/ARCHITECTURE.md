# Architecture

StackMedicAI.slnx contains nine projects. Web hosts interactive Blazor components on the server. The hybrid client renders those components in a MAUI WebView. Web calls the API from its server, so localhost in BackendUrl is relative to the Web process.

```mermaid
flowchart LR
  W[Web] --> S[Shared Razor pages and services]
  M[MAUI Windows and Android] --> S
  M --> L[SQLite and SecureStorage]
  S -->|REST and SignalR| A[API]
  A --> B[Application]
  B --> D[Domain]
  A --> I[Infrastructure]
  I --> P[(Supabase PostgreSQL)]
  I --> G[Gemini via Semantic Kernel and embeddings]
  I -->|Development demo origin| E[DemoAPI]
  T[Tests] -. exercises .-> A
```

| Project | Responsibility |
|---|---|
| StackMedicAI.Domain | Entities, enums and state |
| StackMedicAI.Application | DTOs, repository interfaces, validation and workflows |
| StackMedicAI.Infrastructure | EF Core, Identity, HTTP execution, AI, retrieval, memory cache and workers |
| StackMedicAI.API | Controllers, JWT validation, DI and monitoring hub |
| StackMedicAI.Shared | Pages, layout, themes, typed API clients and session interfaces |
| StackMedicAI.Web | Browser host, sign-in, server circuits and PWA assets |
| StackMedicAI | Android and Windows host, local storage and sync |
| StackMedicAI.DemoAPI | Controlled demonstration responses |
| StackMedicAI.Tests | Regression and integration tests |

## Failure flow

```mermaid
sequenceDiagram
  participant U as Developer
  participant A as API
  participant P as PostgreSQL
  participant Q as Diagnostic worker
  participant H as Monitoring hub
  U->>A: Run owned endpoint
  A->>P: Check role, project and endpoint
  A->>A: Validate destination and execute GET
  A->>P: Save run and failure incident
  A->>P: Store alert
  A->>Q: Queue incident ID
  A->>H: Publish to subject
  H-->>U: Failure and run events
  Q->>P: Load evidence and approved knowledge
  Q->>P: Save report state
```

The monitoring worker selects due enabled endpoints. A passing retest can recover an incident. The dashboard uses a scoped aggregate and a short memory cache with invalidation on changes. Cache, queue and concurrency guards are process-local. A second API instance would require coordination for monitoring, job durability and event distribution. Web circuits also need affinity when scaled out.

The Web service worker registers a fetch listener without offline response storage. Offline results belong to MAUI. See [database](DATABASE.md) and [AI](AI_RAG.md).
