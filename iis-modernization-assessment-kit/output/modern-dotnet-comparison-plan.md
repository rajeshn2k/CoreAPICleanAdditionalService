# Modern .NET Comparison Plan

> **SYNTHETIC DATA NOTICE**: This plan is derived from a synthetic baseline dataset. All referenced metric values are illustrative. All acceptance thresholds labeled "proposal" require review and approval by the appropriate stakeholders before use as migration acceptance criteria.

**Version**: 1.0  
**Analyst**: Kiro AI assessment workflow v1.0  
**Companion documents**: `assessment-report-2.md`, `data-quality-report-2.md`, `metrics-summary-2.csv`

---

## 1. Purpose

This plan defines the conditions, workload parameters, and measurement approach required for a valid performance and reliability comparison between:

- **Legacy**: IIS 10.0 / ASP.NET on .NET Framework, app pool `LegacyOrdersPool`, host `LEGACY-WEB-01`
- **Modern**: The migrated application running on modern .NET (8+ recommended), deployed in an equivalent or defined target environment

The goal is to produce a comparison that is evidence-based, not aspirational. Numbers from this synthetic dataset cannot be used as acceptance thresholds without real production measurement first.

---

## 2. Workload Equivalence Requirements

A comparison is only valid when both systems receive equivalent workloads. The following conditions must all be satisfied simultaneously.

### 2.1 Endpoint mix

The endpoint mix observed in the IIS log (approximate percentages based on the synthetic dataset):

| Endpoint | Method | Approximate share |
|----------|--------|-------------------|
| `/api/products` | GET | ~20% |
| `/api/orders` | GET | ~11% |
| `/api/orders` | POST | ~11% |
| `/api/customers` | GET | ~18% |
| `/reports/daily` | GET | ~22% |
| `/Account/Login` | POST | ~18% |

**Action required before comparison**: confirm the real production endpoint mix from full IIS logs (7+ days). The synthetic distribution may not reflect actual traffic.

### 2.2 Payload characteristics

- Request body sizes for POST `/api/orders` and POST `/Account/Login` must match production payloads.
- Response sizes vary in the IIS log (`sc-bytes` range 509–11,998 bytes in the dataset). Use representative response body sizes from production or a schema-driven test data generator.
- Do not test with empty or trivially small payloads; they will not stress serialization, binding, or response buffering.

### 2.3 Authentication path

- All endpoints are served over HTTPS port 443. TLS overhead must be included in both legacy and modern tests.
- `/Account/Login` appears in the endpoint mix. If the authentication path changes (e.g., from forms-based to JWT/OAuth), the latency profile of login requests will change. Document any authentication differences and account for them in comparisons.

### 2.4 Dependency topology

- **SQL dependency is confirmed**. Both legacy and modern services must connect to either (a) the same test database with equivalent schema, data volume, and query plans, or (b) a representative copy with documented differences.
- Do not use in-memory mocks for SQL in the comparison run. The SQL latency is a primary contributor to the stress window. Mocking it out would eliminate the most important failure scenario.
- If the modern service introduces a caching layer not present in legacy, document it explicitly and test both with and without the cache.

### 2.5 Data volume

- The `/reports/daily` endpoint took 2,679–5,846 ms during the stress window and 55–380 ms normally. Report query duration is likely data-volume-dependent. Use equivalent data volume in the test database for both environments.

### 2.6 Warm-up policy

- **IIS .NET Framework**: the application domain must be warmed up before measurements begin. Cold-start JIT, module initialization, and connection pool establishment inflate early latency. Use Application Initialization (IIS `preloadEnabled`) or run at least 2 minutes of load before recording measurements.
- **Modern .NET**: the runtime must also be warmed. Use ReadyToRun (R2R) compilation if applicable. Run a warm-up phase of equal duration. Document whether AOT is used.
- **Record warm-up duration** and exclude warm-up requests from baseline calculations.

### 2.7 Hardware and instance normalization

- Both systems must run on hardware of documented and comparable capability.
- If the modern service runs on a different server class, cloud VM size, or container resource limit, document the difference and do not make direct numeric comparisons without noting the hardware delta.
- If the modern deployment scales horizontally (multiple instances), measure per-instance metrics and also aggregate metrics. The legacy baseline is single-instance.

### 2.8 Load generation configuration

- Use the same load generator, scenario file, and ramp-up curve for both systems.
- Target a steady-state throughput matching the PerfMon `Requests/Sec` baseline of **~18.6 req/sec** (mean, PID 4120 normal period) as the baseline load level.
- Also test at **~52 req/sec** (the stress window counter value) to compare behavior under elevated load.
- Use the same test duration (minimum 30 minutes at steady state; 60 minutes preferred for GC and memory trend assessment).

### 2.9 Measurement duration

- **Minimum**: 30 minutes at steady state after warm-up.
- **Recommended**: 60 minutes to allow GC to reach steady state and to observe memory trends.
- **Extended (optional)**: 4 hours to observe behavior analogous to what the nightly recycle may be compensating for.

---

## 3. Measurements to Capture on Both Systems

### 3.1 HTTP layer (request-level)

| Metric | Legacy collection | Modern collection |
|--------|------------------|-------------------|
| Latency P50, P90, P95, P99, max | IIS W3C `time-taken` | ASP.NET middleware timing, load generator response time |
| Throughput (req/sec) | ASP.NET PerfMon counter | `http.server.request.duration` (OpenTelemetry), load generator TPS |
| HTTP status distribution | IIS W3C `sc-status` | Middleware / load generator |
| 4xx rate | IIS W3C | Middleware |
| 5xx rate | IIS W3C | Middleware |
| Error rate under SQL latency injection | IIS W3C during injected delay | Load generator + tracing |

### 3.2 Process and resource (host/container level)

| Metric | Legacy collection | Modern collection |
|--------|------------------|-------------------|
| CPU % (process-level) | `\Process(w3wp)\% Processor Time` (add to collection) | Container CPU request/limit; `process.cpu.time` (OpenTelemetry) |
| Working Set (resident memory) | `\Process(w3wp)\Working Set - Private` | Container memory usage (`container_memory_working_set_bytes`); `process.memory.usage` |
| Private Bytes (committed) | `\Process(w3wp)\Private Bytes` | Not directly equivalent; monitor heap + native allocation |
| Thread count | `\Process(w3wp)\Thread Count` | `process.thread.count` (OpenTelemetry / `dotnet-counters`) |
| Handle count | Not in this dataset — add | `process.open_file_descriptors` or OS metrics |

### 3.3 Runtime / GC (CLR metrics)

**Important**: `.NET Framework CLR PerfMon counters` and **modern .NET runtime counters** are not one-to-one equivalents. The table below maps concepts, not counter names.

| Concept | .NET Framework counter | Modern .NET equivalent |
|---------|----------------------|----------------------|
| GC % CPU time | `\.NET CLR Memory(w3wp)\% Time in GC` | `dotnet.gc.duration` (OTel) or `time-in-gc` EventCounter; semantics differ |
| Heap size (all generations) | Sum of Gen heaps — not in this dataset | `dotnet.gc.heap.total_allocated` (OTel 1.5+), `gc-heap-size` EventCounter |
| LOH size | `\.NET CLR Memory(w3wp)\Large Object Heap size` | `dotnet.gc.heap.total_allocated` with LOH tracking; LOH behavior changed in .NET 5+ (POH introduced) |
| Gen 0 collections | `\.NET CLR Memory(w3wp)\# Gen 0 Collections` | `dotnet.gc.collections` with `generation=gen0` label (OTel) |
| Gen 1 collections | `\.NET CLR Memory(w3wp)\# Gen 1 Collections` | `dotnet.gc.collections` with `generation=gen1` label |
| Gen 2 collections | `\.NET CLR Memory(w3wp)\# Gen 2 Collections` | `dotnet.gc.collections` with `generation=gen2` label |
| Thread-pool queue depth | Not collected in this dataset | `dotnet.thread_pool.queue.length` (OTel) or `threadpool-queue-length` EventCounter |
| Thread-pool threads | `\Process(w3wp)\Thread Count` (all threads) | `dotnet.thread_pool.thread.count` (OTel) or `threadpool-thread-count` EventCounter (worker threads only) |

**Key difference**: Modern .NET uses EventCounters, `System.Diagnostics.Metrics`, and OpenTelemetry instrumentation instead of Windows PerfMon. Collection tooling differs (`dotnet-counters`, `dotnet-trace`, Application Insights, Prometheus+OTEL). Ensure the collection mechanism is validated before the comparison run.

**LOH note**: modern .NET 5+ introduced the Pinned Object Heap (POH), which changes how pinned allocations interact with the LOH. Direct LOH size comparisons may not be meaningful without understanding allocation patterns in both runtimes.

### 3.4 ASP.NET / application queue

| Metric | Legacy collection | Modern collection |
|--------|------------------|-------------------|
| Application request queue depth | `\ASP.NET Applications(__Total__)\Requests In Application Queue` | `kestrel.active_connections`, `http.server.active_requests` (OTel), or middleware queuing metrics |
| Requests/sec (application level) | `\ASP.NET Applications(__Total__)\Requests/Sec` | `http.server.request.duration` count rate (OTel), load generator TPS |

**Note**: the ASP.NET `Requests In Application Queue` counter is specific to the System.Web / IIS integrated pipeline. Kestrel (modern .NET HTTP server) does not have a direct equivalent queue counter. Monitor the load generator's client-side queue and connection timeout rates instead.

### 3.5 Dependency (SQL)

| Metric | Collection method (both systems) |
|--------|----------------------------------|
| SQL command duration | Structured logging, Application Insights dependencies, or OpenTelemetry `db.client.operation.duration` |
| SQL timeout count | Error logging; application metrics |
| Connection pool size | `\\.NET Data Provider for SqlServer\\*` (Framework) or `SqlClientEventSource` / OTEL (modern .NET) |
| Active SQL connections | SQL Server DMV `sys.dm_exec_sessions` (counts sessions from both environments) |

---

## 4. Specific Comparison Scenarios

### Scenario A: Steady-state baseline

**Purpose**: establish normal operating baseline on both systems.  
**Load**: 18.6 req/sec sustained, endpoint mix as defined in §2.1.  
**Duration**: 60 minutes after 10-minute warm-up.  
**Measurements**: all metrics in §3.  
**Pass criterion**: latency P95 ≤ 375 ms (proposal), 5xx rate < 0.5% (proposal).

### Scenario B: SQL latency injection

**Purpose**: compare thread-pool / async behavior under slow SQL dependency.  
**Method**: use a SQL proxy or slow query to inject a 3,000 ms delay on order-related queries for a sustained 10-minute window, then remove the delay.  
**Load**: 18.6 req/sec sustained.  
**Measurements**: thread count growth, queue depth, latency P99, 5xx rate, memory growth, time-to-recover after delay removal.  
**Expected difference (hypothesis)**: modern .NET async/await should prevent thread-pool exhaustion during the SQL wait; thread count should remain stable; memory should not spike. This hypothesis must be verified, not assumed.

### Scenario C: Elevated load

**Purpose**: compare behavior at ~3× baseline load.  
**Load**: 52 req/sec (stress window ASP.NET counter value).  
**Duration**: 15 minutes.  
**Measurements**: latency P99, 5xx rate, CPU, memory.  
**Note**: modern .NET may scale differently. If autoscaling is enabled, document the scaling behavior separately.

### Scenario D: Recovery from recycle / restart

**Purpose**: compare startup / warm-up latency.  
**Method**: kill the worker process (or container) while under 18.6 req/sec load; measure time to full recovery (P95 latency back below 375 ms).  
**Legacy**: IIS will recycle and start a new w3wp; measure using IIS log entries and event log.  
**Modern**: container / pod restart; measure via load generator and health probe metrics.

---

## 5. Acceptance Criteria Template

For each validation target from `assessment-report-2.md` §13, the following fields must be completed before the comparison run:

```
Target ID:
Metric name and collection method (legacy):
Metric name and collection method (modern):
Legacy baseline value (from real production, not synthetic):
Proposed threshold:
Measurement conditions (load, duration, warm-up):
Approved by:
Approval date:
```

---

## 6. Exclusions and Boundaries

The following are **explicitly out of scope** for the runtime comparison and must be handled separately:

| Item | Why excluded |
|------|-------------|
| SQL query optimization | A dependency concern, not a runtime concern; will affect both systems equally |
| Authentication system changes | If auth mechanism changes, latency difference is not attributable to .NET version |
| Infrastructure scaling (more servers) | Scaling changes capacity, not per-instance efficiency; compare per-instance first |
| Cold-start latency in serverless | Out of scope for IIS-to-Kestrel comparison |
| Feature changes in the migrated application | The comparison must be on equivalent functionality |

---

## 7. Limitations of This Plan

- **Based on synthetic data**: all legacy baselines referenced are illustrative. Real production measurement is required before this plan can be executed.
- **Single-server scope**: the legacy system may operate behind a load balancer with multiple instances. This plan addresses single-instance comparison. Scale-out behavior requires a separate test.
- **SQL dependency not modelled**: the SQL server behavior during load testing is not specified. A representative database environment is a prerequisite for a valid comparison.
- **No business SLO input**: the proposed acceptance thresholds have no business SLO backing. Product owners must define acceptable latency and error rate before the thresholds become contractual.
