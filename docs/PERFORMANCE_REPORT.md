# Performance report · 16 December 2026

All elapsed times are milliseconds on the development laptop. Each row is a single observation unless multiple samples are shown. These measurements include client and network costs. No throughput, percentile or production SLA claim is supported.

## Local HTTPS services

The launcher started the existing Sapphire binaries and polled /health using Windows curl. The first start is process-cold with unknown OS cache state. The second is an immediate process restart. No machine reboot or cache flush was performed.

| Measurement | First start | Restart |
|---|---:|---:|
| API ready | 3860 | 3027 |
| Web ready | 3095 | 3401 |
| Web login page first / repeat, HTTP 200 | 768 / 284 | 828 / 202 |
| Anonymous projects first / repeat, HTTP 401 | 257 / 218 | 256 / 169 |

Earlier Phase 8B and Sapphire Web readiness was 2708 and 2684. This pair took 411 and 717 ms longer than the previous Sapphire result. Web restart was slower than first launch. The earlier Sapphire login page took 506 / 56. This run started a separate curl process per call, so avoid attributing differences to application code alone.

## Chrome with synthetic and live data

Chrome used a fresh profile, a real Web host and a polling check at roughly 100 ms intervals. The fixture used a local REST stub. The live run used the API with temporary Supabase users and a process-only Npgsql pool capped at five. Sign-in includes authentication through dashboard card availability. Full navigations end when the heading is present, before all data necessarily arrives.

| Browser action | Fixture | Live |
|---|---:|---:|
| Login heading | 1595 | 796 |
| Sign-in to dashboard cards | 2954 | 3871 |
| Projects heading | 578 | 645 |
| Notifications heading | 833 | 2622 |
| Profile heading | 1565 | 1165 |
| Notifications revisit | 814 | 664 |

The first live inbox navigation took 1958 ms longer than the revisit. One pair cannot isolate the cause. Previous Sapphire fixture measurements used different milestones. Restored dashboard heading took 272 and chart 330, compared with Phase 8B 306 and 338. Earlier client-side project clicks took 182 / 45 and dashboard clicks 93 / 77. Those clicks exclude full document navigation and sign-in.

## Live API with temporary records

| Call group | Elapsed ms |
|---|---|
| Three registrations | 3787, 2752, 2558 |
| Developer, Developer and Admin login | 1065, 817, 778 |
| Admin dashboard, users, knowledge, settings | 1046, 776, 755, 446 |
| Project create, update, read, delete | 948, 1071, 634, 885 |
| Endpoint create, update, list, delete | 1184, 1225, 970, 1164 |
| Test execution including remote 503 and 200 | 2960, 2000 |
| Developer dashboard consecutive reads | 993, 1254, 405 |
| Test cases, history page, monitoring | 717, 1073, 659 |
| Incidents, diagnostics, inbox, knowledge | 1008, 741, 692, 666 |
| Mark all read | 756 |

Dashboard reads still verify the current role. The third call was fastest, but the second was slower than the first. These timings alone cannot establish a cache hit.

## Final verification with saved settings

After the authentication change, a separate run using the original unpooled configuration reached API health in 4808 ms. Registration took 15773 ms, successful login 2933 ms, wrong-password rejection 3496 ms and the first dashboard API call 3013 ms. A separate connection opened in 2726 ms, then returned the document count in 367, 226, 223 and 222 ms. Registration remains slow. Network conditions and different pool settings preclude a direct before-and-after speedup claim.

## Database and bottleneck

Direct Npgsql probes ran four consecutive approved-document counts per open connection. Each returned 22. The database is remote. The command timer includes round-trip latency.

| Connection open | First count | Three subsequent counts |
|---:|---:|---|
| 8666 | 1305 | 1092, 356, 350 |
| 21249 | 1525 | 418, 393, 1225 |
| 3278 | 451 | 220, 217, 217 |
| 3022 | 415 | 237, 235, 235 |

Earlier connection setup took 5694. Earlier same-snapshot dashboard SQL improvements reduced Developer reads from 1901 to 227 and Admin reads from 2772 to 314. The count query measures a different workload.

Connection setup dominates repeated reads. Initial probes also encountered EOF, I/O and timeouts. Two registration attempts returned HTTP 400 after 32905 and 14428. Both accounts were confirmed absent. The successful pooled run followed network recovery and a warm-up call. Pooling alone cannot be credited for that recovery.

The stored connection configuration disables client pooling. AuthController now opens one scoped relational connection per valid action and closes it in a finally block. This avoids repeated handshakes between Identity operations without changing stored settings, retrying writes or skipping role checks. The temporary pool override was confined to the live workflow run.

## Recovery timings

Each row measures a different recovery condition on the development machine.

| Path | Observation after connectivity returned |
|---|---|
| Chrome to Blazor Server | Reconnect dialog closed in 5.42 s after a 23.73 s interruption. |
| Shared client to monitoring hub | Connected state returned in 7.46 s on the first run and 7.90 s on the post-fix run. |
| Windows MAUI | Unread badge returned in 14.41 s after access to the API resumed. |

The browser and native paths used the running development services. The shared client check used the compiled library. These individual observations do not establish a performance baseline. See the [testing report](TESTING_REPORT.md#final-stabilization).
