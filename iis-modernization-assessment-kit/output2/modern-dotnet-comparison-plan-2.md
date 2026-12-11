# Modern .NET Comparison Plan (v2)

> **⚠️ SYNTHETIC DATA NOTICE**: This plan is derived from a synthetic baseline dataset. All referenced metric values are illustrative training examples and do not represent any real production system. All acceptance thresholds are **proposals** until reviewed and approved by the relevant business, SRE, and architecture stakeholders.

**Version**: 2.0  
**Companion documents**: `assessment-report-2.md`, `data-quality-report-2.md`, `metrics-summary-2.csv`  
**Analysis basis**: IIS W3C log (9,460 requests, 2026-11-24 08:00–17:00), PerfMon (1,635 counter-samples, 15 counters, PIDs 4120 and 6384), Windows events (17), application log (52 entries), incidents (5)

---

## 1. Purpose and Scope

This plan specifies the conditions, workload parameters, measurement approach, and counter-mapping required to compare:

- **Legacy**: IIS 10.0 / ASP.NET on .NET Framework 4.x, app pool `LegacyOrdersPool`, host `LEGACY-WEB-01`, single instance
- **Modern**: The migrated application on modern .NET 8 (or later), Kestrel HTTP server, deployed to an equivalent or explicitly documented environment

The objective is a measurement-backed comparison — not an assumption-backed one. No metric from this synthetic dataset should be used directly as a production acceptance threshold without collecting real production data first.

---

## 2. Pre-Conditions: Address Before Running Comparison

The following items must be resolved before comparison results are interpretable. They are not recommendations for the modernization itself — they are pre-conditions for a valid test.

| Pre-condition | Why it matters | Action required |
|---|---|---|
| SQL missing index (IX_OrderLines_OrderId_Status) | INC-2402 confirmed this index was absent; it caused DB timeouts. If the modern service runs against the same database without the index, SQL timeout behavior contaminates the runtime comparison. | Confirm index is added in the test database before running any comparison scenario |
| Unbuffered BinaryWrite in ReportsController | FINDING-04 (OOM risk). If this is not fixed, the modern service will also OOM on large reports — masking any runtime improvement. | Fix ReportsController to use streaming response (HttpContext.Response.Body) before comparison |
| App pool private memory limit configuration | The 2,000 MB limit triggered the 2026-11-24 recycle. The modern deployment may have different container memory limits. | Document both: legacy app pool limit and modern container/pod memory limit |
| IIS log timezone confirmation | Timezone is assumed EST (UTC-5) but not confirmed. If wrong, all cross-source correlations shift 5 hours. | Confirm with `tzutil /g` on LEGACY-WEB-01 before production data collection |
| Nightly recycle as compensating control | The nightly 02:00 recycle likely compensates for the ~144 MB/h working set growth observed in the normal period. If the modern service also has a memory growth pattern, it needs equivalent housekeeping. | Run the modern service for 8+ hours under sustained load without forced restarts; measure memory trend |

---

## 3. Workload Equivalence Requirements

A comparison is only valid when both systems receive the same workload. All conditions below must hold simultaneously.

### 3.1 Endpoint Mix

Based on the full 9,460-request day (synthetic; use production IIS logs for the real mix):

| Endpoint | Method | Share in this dataset |
|---|---|---|
| GET /reports/daily | GET | 21.9% (2,070 of 9,460) |
| GET + POST /api/orders | GET + POST (roughly equal) | 21.5% (2,038) |
| GET /api/products | GET | 20.4% (1,931) |
| GET /api/customers | GET | 18.4% (1,737) |
| POST /Account/Login | POST | 17.8% (1,684) |

**Action**: confirm the real production endpoint mix from ≥7 days of IIS logs before fixing the load generator scenario. The synthetic mix may not match production.

### 3.2 Payload Sizes

- **GET /reports/daily**: IIS log `sc-bytes` range 5,000–50,000 bytes in the synthetic data. This endpoint hit an OutOfMemoryException at 12,582,912 bytes (12 MB). The comparison must include at least one scenario with a large report (≥5 MB response) to exercise streaming behavior.
- **POST /api/orders**: `cs-bytes` range 500–2,000 bytes request; `sc-bytes` range 200–2,000 bytes response.
- **POST /Account/Login**: `cs-bytes` 200–600 bytes.
- **GET /api/products**: `sc-bytes` 500–8,000 bytes — smallest responses; likely cache-assisted (P95=238ms, zero 5xx).

### 3.3 Authentication Path

- Port 443 / HTTPS throughout. TLS overhead must be present in both environments.
- `POST /Account/Login` has an 8.4% auth failure rate (sc-substatus=2, ACL access denied on login). The load scenario should include a realistic proportion of failed logins (do not test with 100% success — it understates login overhead).
- 157 of 1,684 login requests (9.3%) used service account `CORP\svc-orders`. If the authentication mechanism changes in the modern service (e.g., from forms-based to JWT), the latency profile of the login endpoint changes. Document any difference.
- 33 `429 Too Many Requests` responses on login indicate a rate-limiting policy. Confirm whether this policy exists in the modern service and configure the load generator to respect it.

### 3.4 SQL Dependency — the Critical Variable

The SQL dependency (`SQLPROD01`, `OrdersDB`) is the confirmed root cause of the two most significant incidents in this dataset. The comparison environment must include equivalent SQL behavior:

- Same database schema, representative data volume, and query plans as the target production environment.
- The missing index (IX_OrderLines_OrderId_Status) must be present for fair-state comparison. Run a separate **regression scenario** with the index removed to measure SQL resilience independently.
- Do not use an in-memory stub for SQL. Stubbing eliminates the most important failure mode and produces results that do not predict production behavior.
- If the modern service introduces a caching layer or connection pool changes, document and test with and without the cache.

### 3.5 Data Volume for Reports

`/reports/daily` takes a mean of 320ms (steady-state P95=689ms) in the synthetic data. Report generation time is data-volume-dependent. Ensure the test database contains a representative volume of reportable data for both environments.

### 3.6 Warm-Up Policy

Both runtimes require warm-up before measurements are collected:

| Runtime | Warm-up approach | Observed warm-up time (synthetic) |
|---|---|---|
| .NET Framework / IIS | Application Initialization (`preloadEnabled=true`); cache warm-up at startup | 2,638ms (PID 4120) / 2,771ms (PID 6384) for cache; JIT is concurrent with early requests |
| Modern .NET / Kestrel | ReadyToRun (R2R) or AOT if applicable; run load for ≥5 minutes before recording | Expect similar or shorter due to tiered compilation |

**Rule**: collect no latency measurements during the first 5 minutes of load. Record warm-up duration and exclude warm-up requests from baseline calculations.

### 3.7 Hardware and Instance Normalization

- Document the CPU model, core count, RAM, and storage tier for both legacy and modern hosts.
- If the modern service runs in a container, document CPU request/limit and memory request/limit. The legacy baseline is a single bare-metal or VM instance with no explicit CPU capping.
- Do not compare a CPU-capped container to an uncapped legacy VM without normalizing.
- If the modern deployment scales horizontally, measure per-instance metrics separately from aggregate metrics. The legacy baseline is a single instance.

### 3.8 Load Generation

| Parameter | Value |
|---|---|
| Baseline load level | ~16.92 req/sec (match ASP.NET counter normal mean from PerfMon) |
| Peak load level | ~25.5 req/sec (normal counter range top) |
| Stress load level | ~50 req/sec (approximate stress window counter value — for resilience testing only) |
| Ramp-up | 2-minute linear ramp to steady state |
| Measurement duration | ≥60 minutes at steady state after warm-up |
| Memory trend duration | ≥4 hours (to observe working set growth comparable to the 144 MB/h observed in PID 4120) |
| Endpoint mix | As per §3.1 |
| SQL latency injection | 3,000ms delay on `GetOrderLines` / `SubmitOrder` for 10 minutes; then remove |

---

## 4. Measurements to Capture on Both Systems

### 4.1 HTTP Layer

| Metric | Legacy collection | Modern collection |
|---|---|---|
| Latency P50 / P90 / P95 / P99 / max | IIS W3C `time-taken` per request | Load generator response time + ASP.NET middleware timing (OpenTelemetry `http.server.request.duration`) |
| Throughput (req/sec) | ASP.NET PerfMon counter + IIS log rate | `http.server.request.duration` count rate; load generator TPS |
| HTTP status distribution | IIS W3C `sc-status` | Middleware / load generator |
| 5xx rate | IIS W3C | Middleware |
| 4xx rate | IIS W3C | Middleware |
| Sub-status codes for 401 | IIS W3C `sc-substatus` | Custom middleware attribute or access-denied event |
| Rate-limiting (429) frequency | IIS W3C | Middleware / rate-limiter middleware |

### 4.2 Process and Resource

| Metric | Legacy collection | Modern collection |
|---|---|---|
| CPU % (host) | `\Processor(_Total)\% Processor Time` | Host OS metric / container CPU metric |
| CPU % (process) | `\Process(w3wp)\% Processor Time` | `process.cpu.time` (OpenTelemetry); container `container_cpu_usage_seconds_total` |
| Working Set (resident RAM) | `\Process(w3wp)\Working Set - Private` | `process.memory.usage` (OTel); container `container_memory_working_set_bytes` |
| Private Bytes (committed) | `\Process(w3wp)\Private Bytes` | Not directly equivalent in .NET Core/5+; monitor GC heap + native allocations separately |
| Thread count | `\Process(w3wp)\Thread Count` | `process.thread.count` (OTel) or `dotnet-counters threadpool-thread-count` |
| Handle count | `\Process(w3wp)\Handle Count` | OS-level file descriptor count (`process.open_file_descriptors`) |
| Requests rejected | `\ASP.NET\Requests Rejected` | Kestrel connection/request rejection metrics; load generator error count |

### 4.3 Runtime / GC

**Critical note**: .NET Framework CLR PerfMon counters do NOT map one-to-one to modern .NET runtime counters. The table below maps **concepts**, not counter names. Using the same counter name in both environments will produce incorrect comparisons.

| Concept | .NET Framework counter | Modern .NET equivalent | Semantic difference |
|---|---|---|---|
| GC % CPU time | `\.NET CLR Memory(w3wp)\% Time in GC` | `dotnet.gc.duration` (OTel 1.5+) or `time-in-gc` EventCounter | OTel counter measures actual GC pause time, not a sampled ratio |
| Total managed heap size | Sum of Gen heaps (not in this dataset) | `dotnet.gc.heap.total_allocated` (OTel) or `gc-heap-size` EventCounter | Semantics differ; OTel reports allocated bytes not committed |
| LOH size | `\.NET CLR Memory(w3wp)\Large Object Heap size` | No direct equivalent in OTel 1.5; monitor `dotnet.gc.heap.total_allocated` by generation | .NET 5+ introduced Pinned Object Heap (POH); LOH behavior changed |
| Gen 0 collections | `\.NET CLR Memory(w3wp)\# Gen 0 Collections` (cumulative) | `dotnet.gc.collections{generation="gen0"}` (OTel) | OTel is a counter (rate), not cumulative count; calculation differs |
| Gen 1 collections | `\.NET CLR Memory(w3wp)\# Gen 1 Collections` | `dotnet.gc.collections{generation="gen1"}` | Same semantic note |
| Gen 2 collections | `\.NET CLR Memory(w3wp)\# Gen 2 Collections` | `dotnet.gc.collections{generation="gen2"}` | Same semantic note |
| Thread-pool queue depth | Not collected in this dataset | `dotnet.thread_pool.queue.length` (OTel) or `threadpool-queue-length` EventCounter | New metric with no legacy equivalent in this dataset |
| Thread-pool thread count | `\Process(w3wp)\Thread Count` (all threads) | `dotnet.thread_pool.thread.count` (OTel) or `threadpool-thread-count` EventCounter (worker threads only) | Legacy counter includes all threads; modern OTel is worker threads only |
| Allocation rate | Not collected in this dataset | `dotnet.gc.heap.total_allocated` rate | No baseline available from legacy dataset |

**Recommended collection tooling for modern .NET**: `dotnet-counters`, `dotnet-trace`, or OpenTelemetry SDK + Prometheus exporter + Grafana. Do not rely solely on Windows PerfMon when moving to Kestrel / Linux containers.

### 4.4 Application Queue

| Metric | Legacy collection | Modern collection |
|---|---|---|
| Request queue depth | `\ASP.NET Applications(__Total__)\Requests In Application Queue` | Kestrel does not have an equivalent ASP.NET queue counter. Use `kestrel.active_connections`, `http.server.active_requests`, or the load generator's client-side pending request count |
| Requests/sec at the application | `\ASP.NET Applications(__Total__)\Requests/Sec` | `http.server.request.duration` count rate (OTel) |

### 4.5 SQL / Dependency

| Metric | Collection method (both environments) |
|---|---|
| SQL command duration | Structured logging with `durationMs`; OpenTelemetry `db.client.operation.duration` |
| SQL timeout count | Error logging; application metrics |
| Connection pool utilization | `SqlClientEventSource` / OpenTelemetry `db.client.connection.count` for modern .NET; `\\.NET Data Provider for SqlServer\\*` for legacy |
| Active sessions on SQL Server | `sys.dm_exec_sessions` on SQLPROD01 (compare during both tests) |

---

## 5. Specific Comparison Scenarios

### Scenario A: Steady-State Baseline
**Purpose**: Establish normal operating baseline on both systems under equivalent realistic load.  
**Load**: 16.92 req/sec sustained, endpoint mix per §3.1, SQL connection pool healthy.  
**Duration**: 60 minutes at steady state after 5-minute warm-up.  
**Measurements**: all in §4.  
**Pass criterion (proposal)**: P95 ≤ 397ms; 5xx rate < 0.5%; thread count at steady state ≤ 100 worker threads.  

### Scenario B: SQL Latency Injection
**Purpose**: Compare how legacy synchronous SQL calls vs. modern async/await handles downstream latency.  
**Method**: Inject a 3,000ms delay on `GetOrderLines` and `SubmitOrder` queries via a SQL proxy or deliberate slow query for a 10-minute window, then remove.  
**Load**: 16.92 req/sec during injection.  
**Expected difference (hypothesis only)**: Modern .NET async/await should not hold CLR thread-pool threads during the SQL wait; thread count should remain near steady state; the application request queue should not spike. This is a hypothesis — the comparison must verify it.  
**Measurements**: thread count before/during/after injection; queue depth; P99 latency; 5xx rate; memory growth; time-to-recover after injection removed.  
**Legacy baseline from this dataset**: thread count spiked to 236 (3× normal); queue to 79; P99 to 7,919ms; memory to 2,108MB; availability dropped to 79% in the stress window.

### Scenario C: Large Report Response
**Purpose**: Confirm the BinaryWrite OOM defect is eliminated in the modern service.  
**Method**: Call `GET /reports/daily` with a data set that generates ≥10MB response payload.  
**Legacy behavior**: confirmed OOM at 12,582,912 bytes (INC-2405; app log 14:21:58 and 14:22:09).  
**Modern expected behavior**: streaming response via `HttpContext.Response.Body` or `IActionResult` streaming; no OOM; latency proportional to payload size; memory stays bounded.  
**Pass criterion (proposal)**: No 500 responses; working set does not exceed 200% of steady-state value during response streaming.

### Scenario D: Elevated Throughput
**Purpose**: Measure behavior at the top of the observed normal range and at stress levels.  
**Load levels**: 25.5 req/sec (top of normal range); then 50 req/sec (stress counter value) for 15 minutes.  
**Measurements**: P99 latency; 5xx rate; CPU; thread count.

### Scenario E: Process Restart Recovery
**Purpose**: Compare restart/recovery time under load.  
**Method**: Kill the worker process (or container) while under 16.92 req/sec load. Measure time for the service to return to P95 ≤ 397ms and 5xx rate < 1%.  
**Legacy baseline**: PID 4120 → 6384 gap = 21 seconds; first post-recycle PerfMon sample at 10:20 shows CPU=28%, queue=1, mean latency returned within 220 recovery-window requests (mean=198ms vs 169ms pre-incident).  
**Modern target (proposal)**: Health probe detects degraded state within 15 seconds; traffic is redirected. New replica ready within 30 seconds. Zero hard-coded nightly restart required.

---

## 6. Validation Targets — Baseline and Thresholds

These targets are PROPOSALS. All must be approved by business owners and SRE before use as acceptance criteria. The legacy baseline is from this synthetic dataset — real production measurement is required before final thresholds are set.

| Target ID | Metric | Legacy Baseline (synthetic) | Proposed Acceptance Threshold | Measurement Condition | Approval Needed From |
|---|---|---|---|---|---|
| MVT-01 | Steady-state P95 latency (IIS `time-taken` / end-to-end) | 397ms (9,102 steady-state records) | ≤ 397ms (match or improve) | Scenario A, 60-min run, same SQL, same endpoint mix | Product / SRE |
| MVT-02 | Steady-state P99 latency | 669ms | ≤ 669ms (match or improve) | Scenario A | Product / SRE |
| MVT-03 | Steady-state 5xx rate | <0.08% (steady-state) | < 0.5% (allow test noise) | Scenario A | SRE / QA |
| MVT-04 | Thread count under SQL delay injection | 236 peak (3× normal) | Worker thread count stays ≤ 2× steady-state during 3,000ms SQL injection | Scenario B | Architecture |
| MVT-05 | ASP.NET/HTTP queue depth under SQL delay | 79 peak | Active request count stays < 20 during 3,000ms SQL injection | Scenario B | Architecture |
| MVT-06 | Memory at 4-hour sustained load (Working Set) | 660MB start → ~1,230MB projected at 4h (144MB/h rate) | Measure and document; set threshold after real run; must not approach container memory limit | Scenario A extended to 4h | Infrastructure / Architecture |
| MVT-07 | Recovery time from process restart | 21s to new process start; ~220 requests (~13s at 16.92 rps) to reach steady-state latency | ≤ 30s to full readiness (health probe passes, P95 ≤ 397ms) | Scenario E | SRE |
| MVT-08 | Large report response without OOM | OOM at 12MB payload (500 response) | Zero 500 responses on /reports/daily at payloads up to 50MB; working set ≤ 200% steady-state during response | Scenario C | Architecture / QA |
| MVT-09 | GC % time at steady state | 4.25% mean (1.42–7.31% range) | Measure and document; alert threshold to be set from real production data | Scenario A; collect `time-in-gc` EventCounter at 15-sec intervals | Architecture |
| MVT-10 | Login failure rate under equivalent auth config | 8.4% (sc-substatus=2 ACL denial) | Investigate whether the 8.4% is expected (legitimate access denials) or a configuration issue before migration; do not carry an unexplained failure rate forward | Pre-migration investigation | Security / IAM |

---

## 7. Findings that Must Be Fixed Before Migration

These are confirmed issues where carrying the defect into the modern service would produce a flawed comparison or continued production risk:

| Issue | Evidence | Fix Required Before Comparison |
|---|---|---|
| Missing index IX_OrderLines_OrderId_Status | INC-2402 confirmed root cause | Add index to test database; confirm in production |
| Unbuffered BinaryWrite in ReportsController | FINDING-04; INC-2405; app log OOM at 12MB | Rewrite to streaming response before modernization comparison |
| No circuit breaker on day 1 (SQL calls on /api/orders) | App log: circuit breaker opened on 2026-11-25 14:16:04 — first time it appears; legacy code may not have had it at all during 2026-11-24 | Confirm circuit breaker (Polly or equivalent) is present in both legacy-current and modern service before comparison |
| Nightly recycle as a compensating control | 144MB/h WS growth; planned recycle at 02:00 | Determine whether the growth is a known leak before migration; do not assume modern .NET eliminates it without profiling |

---

## 8. Exclusions

The following are out of scope for the runtime comparison and must be handled separately:

| Item | Reason excluded |
|---|---|
| SQL query optimization (beyond the missing index) | A database concern, not a runtime concern; affects both environments equally |
| Network topology changes | Load balancer, CDN, TLS termination changes alter latency independently of .NET version |
| Feature additions during migration | Any new functionality changes the workload; test equivalent features only |
| Cold-start / serverless behavior | Out of scope for IIS-to-Kestrel comparison; relevant only if deploying to Azure Functions or similar |
| Horizontal scale-out behavior | The legacy baseline is single-instance; scale-out testing is a separate capacity planning exercise |

---

## 9. Limitations of This Plan

- **Synthetic data**: all legacy baselines are illustrative. Real production measurement is required before thresholds become contractual.
- **Single server, single day**: the legacy system may run behind a load balancer with multiple IIS instances. Diurnal patterns, weekly peaks, and multi-server behavior are not captured.
- **SQL server behavior not modelled**: the SQLPROD01 database's performance under equivalent test load is unknown. Comparison results depend on consistent SQL behavior.
- **No business SLO input**: the proposed thresholds have no business SLO backing. Product owners must define acceptable latency and error rates.
- **IIS log timezone unconfirmed**: production data collection must confirm timezone before cross-source correlations are used in a production baseline.
- **No correlation ID link between IIS log and application log**: the app log uses `correlationId` fields (e.g., `mock-corr-1001`) but the IIS W3C log has no request ID column. Without distributed tracing or a custom `cs-method` token, individual request chains cannot be traced end-to-end.
