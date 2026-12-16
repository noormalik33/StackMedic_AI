# University requirements

Reviewed the adjacent StackMedic AI.docx, especially sections 9, 12 and 15. The proposal references FS-Semester Project Guideline.pdf. That separate grading document was absent beside the proposal. The ten rows below reflect the proposal's mandatory table. Implementation coverage and runtime verification are separate.

| Requirement | Implementation evidence | Verification boundary |
|---|---|---|
| REST API | API controllers and Shared API services | Health, authorization, tests and browser workflows |
| EF Core | AppDbContext, Npgsql repositories and migrations | Phase 8A schema comparisons and live Supabase project and endpoint CRUD |
| SQLite | MAUI encrypted cached results | 15 earlier isolated checks plus Windows offline project access, session restoration and account switching |
| Cache | DashboardService, MemoryCacheService and invalidation | Scoped cache tests and prior dashboard timings. No claim of caching every endpoint or knowledge query |
| Queue | BackgroundQueue and DiagnosticBackgroundWorker | Incident jobs and deduplication tests. Notifications are also delivered directly |
| Authentication | Identity, JWT, Developer and Admin roles, protected Web cookie | Live login, role denial and cross-owner denial |
| SignalR | MonitoringHub, subject-based routing and shared client | Live two-user isolation, automatic hub reconnect and browser circuit recovery under scoped transport loss |
| Semantic Kernel and RAG | DiagnosticAgent, DocumentIndexer and retrieval service | Phase 8B live generation and approved citation checks |
| Docker | Dockerfiles and compose.yaml | Static review only. Engine unavailable |
| Automated testing | StackMedicAI.Tests xUnit suite | 69 passed on the current Sapphire output |

## Additional scope

The solution includes Windows and Android MAUI targets and a Blazor Web host with a manifest and service worker. The Web client requires a server circuit. The native clients provide offline results. The dashboard requirement maps to summary cards, filterable records, activity charts and the live connection indicator. See the [demo guide](DEMO_GUIDE.md).

The execution scope is allowlisted GET demonstrations. The proposal also discusses configurable requests and broader automation. Do not present arbitrary methods, background notification delivery through a durable broker, full offline Web operation or verified physical-device delivery as completed capabilities. No claim of university acceptance follows from this matrix.
