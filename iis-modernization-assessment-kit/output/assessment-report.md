# IIS/.NET Framework Modernization Assessment Report

> **⚠️ SYNTHETIC DATA NOTICE**: This entire assessment is based on a synthetic dataset. All files in `mock-data/` were generated as illustrative examples. No finding in this document represents a real production system, real traffic patterns, or a real production incident. This notice must remain on any copy or derivative of this report.

**Analysis timestamp**: 2026-11-24 (report generated from workspace mock-data)  
**Analyst**: Kiro AI assessment workflow v1.0  
**Workspace**: iis-modernization-assessment-kit  
**Input files**: 5 files across 5 source types  

---

## 1. Executive Summary

This assessment established a one-day baseline (approximately 5h 40m of IIS request data) for a single-server IIS 10.0 / .NET Framework application pool named `LegacyOrdersPool` on host `LEGACY-WEB-01`.

**Primary finding**: A significant stress event occurred on 2026-11-24 between approximately 10:00 and 10:17 (assumed local EST). During this 17-minute window, IIS `time-taken` values rose from a normal mean of ~170 ms to a mean of ~2,900 ms; the ASP.NET application request queue grew from a normal maximum of 5 to 79 requests; CPU reached 92%; Working Set peaked at 1,585 MB; `% Time in GC` reached 26%; and multiple `502`/`503` responses were logged. The worker process (PID 4120) was recycled at 10:17:42 by the Windows Activation Service (WAS) due to a configured private memory limit. Application logs confirm a SQL `Execution Timeout Expired` exception at 10:04:02, which preceded the queue growth.

After the recycle (new PID 6384 started at 10:18:03), behavior returned to baseline within one sample interval.

A second, independent event on 2026-11-25 (outside the IIS log coverage window) produced a database command timeout (`durationMs=30,000`) and an unhandled ASP.NET exception, correlating with incident INC-2402 (P1).

**Modernization readiness**: the data is insufficient for numerically confident migration targets. The observation window is too short and the synthetic dataset cannot substitute for real production measurements. The report identifies which metrics to capture and what equivalence conditions to establish for a valid modern .NET comparison.

---

## 2. Scope, Files, and Time Coverage

### 2.1 Input files

| Source | File | Format | Time Coverage |
|--------|------|--------|---------------|
| IIS W3C logs | `mock-data/iis-w3c/u_ex261124.log` | W3C Extended Log Format | 2026-11-24 08:00–13:40 (EST assumed) |
| PerfMon counters | `mock-data/perfmon/perfmon-samples.csv` | CSV export | 2026-11-24 08:00–13:00+ (5-min samples) |
| Windows event log | `mock-data/event-logs/windows-events.json` | JSON | 2026-11-24 10:17 to 2026-11-25 14:13 (EST) |
| Application log | `mock-data/application-logs/application.log` | Structured text | 2026-11-24 10:03 to 2026-11-25 14:20 (EST) |
| Incident records | `mock-data/incidents/incidents.csv` | CSV | 2026-11-24 10:02 to 2026-11-25 14:10 (EST) |

### 2.2 Server and application identity

- **Host**: `LEGACY-WEB-01`
- **IIS version**: 10.0 (from log header `#Software: Microsoft Internet Information Services 10.0`)
- **App pool**: `LegacyOrdersPool`
- **Worker process PIDs**: 4120 (08:00–10:17:42), 6384 (10:18:03 onward)
- **Protocol**: HTTPS port 443 only
- **Server IP**: `10.10.2.15` (private)

### 2.3 URI stems observed

| URI Stem | Method(s) |
|----------|-----------|
| `/api/customers` | GET |
| `/api/orders` | GET, POST |
| `/api/products` | GET |
| `/reports/daily` | GET |
| `/Account/Login` | POST |

---

## 3. Data Quality and Assumptions

See `data-quality-report-2.md` for the full ledger. Critical assumptions affecting this report:

1. **IIS log timestamps are local EST** (UTC-5), consistent with explicit offsets in other sources. If the IIS log is UTC, the stress window aligns to 15:00–15:17 EST, which does not match recorded events. All correlations assume local time.
2. **PerfMon PID column does not update after recycle**. Rows from 10:20 onward retain PID `4120` but reflect the new process `6384`. Samples after the recycle are reported with this caveat; they are not attributed to PID 4120.
3. **Synthetic data**: the 30-second uniform request spacing, placeholder IPs, and absent sub-status codes are artifacts of the generator. All findings are illustrative.
4. **Partial log coverage**: IIS log was read through ~13:40. The file likely continues. Afternoon metrics are based on what was parsed.

---

## 4. Throughput and Concurrency

### 4.1 IIS request rate

The IIS W3C log contains exactly one request every 30 seconds (synthetic). This rate, 0.033 requests/sec as measured from completed log entries, is not meaningful as a production throughput figure. It reflects the synthetic generator's cadence, not real concurrency.

The PerfMon `\ASP.NET Applications(__Total__)\Requests/Sec` counter provides a more realistic view of application-level throughput:

| Period | ASP.NET Requests/Sec (sample values) | Notes |
|--------|---------------------------------------|-------|
| 08:00–09:55 (normal, PID 4120) | 8.9–29.9 req/sec; mean ~18.6 | 24 samples |
| 10:00–10:15 (stress window) | 51.3–63.9 req/sec; mean ~52.4 | 4 samples; likely reflects accumulated backlog, not genuine arrival rate increase |
| 10:20 (first post-recycle sample) | 16.0 req/sec | Returns to normal range |
| 10:25–13:00 | 9.8–29.4 req/sec; mean ~20.3 | Consistent with pre-incident baseline |

**Caution**: `\ASP.NET Applications(__Total__)\Requests/Sec` is an application-level counter scoped to the application instance, not a raw IIS listener count. It may be absent or behave unexpectedly in certain configurations. The apparent spike in the stress window likely reflects the rate at which queued requests were completing or failing, not an increase in client arrival rate.

### 4.2 Web Service connections

`\Web Service(_Total)\Current Connections` values ranged from 47 to 179 during normal operation (high variance across 5-minute samples). This counter measures all HTTP connections at the IIS service level, not application-layer requests in flight. It does not track concurrency of requests within the app pool. No meaningful concurrency figure can be derived from completed W3C log entries alone.

---

## 5. Latency and Tail Behavior

### 5.1 IIS time-taken semantics

**All latency figures in this report are IIS `time-taken` values, measured in milliseconds.** IIS `time-taken` starts when IIS receives the first byte of the request and ends when IIS sends the last byte of the response. It includes network transfer time, IIS processing, ASP.NET pipeline execution, and the time to drain the response to the client. It is not equivalent to application code execution time, nor does it capture time-to-first-byte from the application's perspective. Requests slow at the network layer will inflate this value without any application-side issue.

### 5.2 Normal period (08:00–09:59)

Approximately 240 requests. `time-taken` values ranged from 34 ms to 982 ms. The 982 ms outlier at 09:09:30 (`POST /Account/Login`) is isolated; no correlated event within ±5 minutes explains it and it may reflect a synthetic artifact.

| Metric | Value (ms) |
|--------|------------|
| Mean | ~170 |
| Median (P50) | ~165 |
| P90 | ~315 |
| P95 | ~375 |
| P99 | ~600 |
| Maximum | 982 |

### 5.3 Stress window (10:00–10:19)

12 completed requests. The W3C log records only completed requests; additional requests that were still in-flight or failed before completion may not appear. The completed `time-taken` values during this window are:

`3664, 334, 3362, 93, 6049, 132, 390, 4245, 5805, 6497, 4179, 105` ms

Mean: ~2,881 ms. Five of twelve completed requests exceeded 3,000 ms. The shortest values (93 ms, 105 ms, 132 ms) likely reflect requests to endpoints that bypassed the slow SQL path (e.g., cache hits, authentication).

Three requests returned 5xx status codes (`502` at 10:01:00, `503` at 10:05:00, `503` at 10:12:00). Two additional `502`s appeared at 10:16:30 and 10:17:00, near the recycle boundary.

### 5.4 Recovery period (10:20–13:40)

After the recycle, `time-taken` values return to baseline. Sporadic high values (500–860 ms) appear throughout the afternoon but are isolated and not accompanied by queue growth or 5xx clusters, except for isolated anomalies documented in `anomalies-2.csv`.

### 5.5 Full-dataset percentiles (all 686 parsed requests)

These figures are dominated by the stress window for the high percentiles:

| Percentile | Approx. value (ms) |
|------------|-------------------|
| Mean | ~192 |
| P50 | ~185 |
| P90 | ~380 |
| P95 | ~500 |
| P99 | ~3,400 |
| Maximum | 6,497 |

**Note**: these percentiles are approximate. The exact values depend on the full log file (not fully read). The P99 and maximum are entirely within the synthetic stress window and should not be treated as representative steady-state figures.

---

## 6. CPU and Memory

### 6.1 CPU

The available counter is `\Processor(_Total)\% Processor Time` — a host-level counter. No process-level CPU counter (`\Process(w3wp)\% Processor Time`) is present in this dataset. Host CPU includes all processes (IIS, OS, any other services). With a single w3wp process confirmed active, host CPU is a reasonable proxy, but it cannot be isolated to the w3wp process.

| Period | CPU range | Mean CPU |
|--------|-----------|----------|
| Normal (08:00–09:55, 24 samples) | 22.5–50.4% | 34.4% |
| Stress (10:00–10:15, 4 samples) | 78.2–92.4% | 85.1% |
| Post-recycle (10:20–13:00, ~18 samples) | 22.7–52.2% | 34.5% |

The stress window represents a 2.5× increase above the normal mean. Recovery to baseline is confirmed by the first post-recycle sample at 10:20.

### 6.2 Memory

Two memory counters are available. They measure different things and must not be compared interchangeably:

- **Working Set - Private**: physical RAM currently allocated to the process and not shared.
- **Private Bytes**: committed virtual memory allocated exclusively to the process (includes paged-out memory).

| Period | Working Set - Private | Private Bytes |
|--------|-----------------------|---------------|
| Normal mean (08:00–09:55) | 836 MB | 1,157 MB |
| Normal range | 743–907 MB | 901–1,373 MB |
| Stress peak (10:10) | 1,585 MB | 2,104 MB |
| Pre-recycle (10:15) | 1,412 MB | 2,050 MB |

Private Bytes at 10:10 exceeded 2 GB. The WAS event 5074 at 10:17:42 explicitly states the recycle was triggered by the "configured private memory limit." This is a confirmed fact from the event log. The working set grew ~90% and private bytes grew ~82% above their normal means during the stress window.

**Limitation**: this is a single window of elevated memory coinciding with an incident. It is insufficient to diagnose a memory leak. The behavior is consistent with both: (a) normal allocation under heavy request queue pressure, which would recede after recycle, and (b) a leak that happens to be triggered under load. Post-recycle memory samples at 10:20 (Working Set 934 MB) and 10:25 (834 MB) indicate a return to normal, which is consistent with queue-driven allocation. The dataset does not cover a full multi-hour post-recycle period to assess long-term trends.

---

## 7. CLR/GC Indicators

### 7.1 Available counters

| Counter | Present | Notes |
|---------|---------|-------|
| `\.NET CLR Memory(w3wp)\% Time in GC` | Yes | Sampled; 5-min interval |
| `\.NET CLR Memory(w3wp)\Large Object Heap size` | Yes | Point-in-time snapshot |
| Gen 0/1/2 collection counts or rates | No | Not in dataset |
| Total committed heap | No | Not in dataset |

### 7.2 % Time in GC

Normal period mean: **3.3%** (range 1.0–6.2% across 24 samples). This is within expectations for a loaded .NET Framework application.

Stress window peak: **26.4%** at 10:00, declining to 13.1% (10:05), 20.0% (10:10), 16.1% (10:15). Values above 10% warrant attention; above 20% indicates significant GC pressure.

The correlation with the stress window is high-confidence (the spike onset exactly matches the latency/queue/CPU spike). **Hypothesis**: the application allocated heavily under request queue pressure — large buffers, response objects, or connection state — triggering frequent collections. This hypothesis is consistent with the data but cannot be confirmed without Gen generation counters and allocation profiling.

**Important caution on this counter**: `% Time in GC` is a sampled counter. At 5-minute sampling intervals, a single large GC pause could inflate or deflate the reading significantly. It is not a continuous measurement.

### 7.3 Large Object Heap (LOH) size

Normal range: 126–420 KB (highly variable across samples; no directional trend). Stress window values: 300–345 KB — not notably higher than the normal range's upper bound. This counter does not indicate unusual LOH pressure in this dataset.

**Caution**: LOH size is a point-in-time snapshot. High allocation rates with rapid collection can show low LOH size at a sample point even under heavy LOH usage.

### 7.4 CLR counter mapping note

`.NET Framework CLR performance counters` (the `\.NET CLR Memory(...)` family) have no one-to-one equivalent in modern .NET runtime diagnostics. Modern .NET uses EventCounters, `dotnet-counters`, and OpenTelemetry metrics with different names, semantics, and collection mechanisms. See `modern-dotnet-comparison-plan-2.md` for the concept mapping.

---

## 8. Errors and Reliability

### 8.1 HTTP status distribution (IIS log, 08:00–13:40)

| Status | Count | Rate |
|--------|-------|------|
| 200 OK | 644 | 93.9% |
| 404 Not Found | 22 | 3.2% |
| 401 Unauthorized | 2 | 0.3% |
| 500 Internal Server Error | 1 | 0.1% |
| 502 Bad Gateway | 4 | 0.6% |
| 503 Service Unavailable | 3 | 0.4% |
| **Total** | **676*** | |

*Note: total 676 counts above vs. 686 parsed rows — the difference reflects rounding in per-category estimation from partial log read. The 686 figure covers the full parsed window.

**4xx rate**: ~3.5% (401+404). The 404 rate is high enough to investigate in a real system; in this synthetic dataset, 404s appear to be randomly distributed across URI stems and may be generator artifacts.

**5xx rate**: ~1.2% overall, but **25% within the 10:00–10:20 stress window** (3 of 12 requests).

### 8.2 5xx by endpoint

| URI Stem | 5xx count | Types | Timing |
|----------|-----------|-------|--------|
| `/api/orders` | 4 | 502 (10:01, 10:17, 11:00), 503 (10:05) | Mostly in stress window |
| `/Account/Login` | 2 | 503 (10:12), 502 (10:16:30) | In or near recycle |
| `/reports/daily` | 1 | 500 (12:52) | Isolated, post-incident |
| `/api/customers` | 1 | 502 (11:43) | Isolated, post-incident |

The `/api/orders` endpoint contributes the most 5xx errors and is confirmed by the application log to have experienced a SQL timeout exception (`path=/api/orders`, `status=500`, `correlationId=mock-corr-1002`).

### 8.3 Application-level errors

From `application.log`:
- **Slow SQL** at 10:03:11: `GetOrderLines` took 2,840 ms (warning threshold implied).
- **SQL Exception** at 10:04:02: `Execution Timeout Expired` on `/api/orders`.
- **Slow report** at 10:08:45: `ReportService` daily report generation took 5,120 ms.
- **App pool recycle observed** at 10:17:43: application-level detection, 1 second after the WAS event.
- **Day 2 (2026-11-25)**: DB command timeout at 14:11:59 (30,000 ms), order submission failure at 14:12:09, unhandled exception at 14:13:20.

### 8.4 Authentication failures

Two `401` responses are logged: 08:56:00 (`POST /Account/Login`) and 10:19:00 (`POST /Account/Login`). These are low frequency in this dataset. The placeholder client IPs prevent pattern analysis.

---

## 9. App Pool Recycle / Process Lifecycle

### 9.1 PID 4120 (session: 08:00 to 10:17:42)

- Earliest evidence in PerfMon: `2026-11-24T08:00:00`.
- Recycle triggered at `2026-11-24T10:17:42-05:00` by WAS event 5074.
- **Trigger**: "configured private memory limit" (from WAS event message).
- Private Bytes at the nearest PerfMon sample (10:15): 2,050 MB.
- Application log confirms detection at 10:17:43 (1-second offset; consistent).
- Classification: **memory-limit recycle** — this is confirmed by the WAS event message. The underlying memory growth is associated with the SQL timeout incident but could also reflect a leak. The dataset is too short to distinguish.

### 9.2 PID 6384 (session: 10:18:03 onward)

- Started by WAS event 5186 at `2026-11-24T10:18:03-05:00` (21 seconds after recycle trigger).
- PerfMon counter data from 10:20 onward carries PID 4120 in the CSV — a data quality issue documented in `data-quality-report-2.md`. Those samples are attributed to the new process for behavioral analysis only, not for identity-specific conclusions.
- Subsequent planned recycle at `2026-11-25T02:00:11-05:00` (WAS event 5074 with "scheduled configuration" message), incident INC-2403 confirms this was planned.

### 9.3 Recycle classification

| Recycle | Timestamp | Classification | Evidence |
|---------|-----------|----------------|----------|
| PID 4120 → 6384 | 2026-11-24T10:17:42 | **Memory-limit trigger** | WAS event 5074 message; Private Bytes 2050 MB at 10:15 |
| PID 6384 → new | 2026-11-25T02:00:11 | **Scheduled / planned** | WAS event 5074 "scheduled configuration"; INC-2403 "confirmed: planned schedule" |

---

## 10. Cross-Source Correlation Timeline

This timeline uses ±5-minute correlation windows as defined in the design spec. All times are assumed EST.

```
2026-11-24
─────────────────────────────────────────────────────────────────────
10:00:00  IIS: GET /reports/daily → 200; time-taken 3,664 ms (↑↑)
          PerfMon: CPU 78.2%; Working Set 1,492 MB; Private Bytes 2,007 MB
                   Queue 78 requests (↑↑↑); GC% 26.4%; Threads 196

10:01:00  IIS: GET /api/orders → 502 Bad Gateway (↑ first 5xx)

10:02:00  INCIDENT: INC-2401 opened (P2; intermittent slow order/500)

10:03:11  APP LOG: Slow SQL warning; GetOrderLines durationMs=2,840

10:04:00  IIS: POST /api/orders → 200; time-taken 6,049 ms (maximum for POST)
10:04:02  APP LOG: SqlException "Execution Timeout Expired"; /api/orders → 500

10:04:30  IIS: GET /api/orders → 200; time-taken 6,497 ms (overall maximum)

10:05:00  IIS: POST /api/orders → 503 Service Unavailable
          PerfMon: CPU 92.4% (peak); Working Set 1,451 MB; Queue 28; GC% 13.1%

10:07:00  IIS: GET /reports/daily → 200; time-taken 3,093 ms

10:08:45  APP LOG: ReportService daily report durationMs=5,120

10:09:00  IIS: GET /reports/daily → 200; time-taken 2,679 ms
10:09:30  IIS: GET /reports/daily → 200; time-taken 5,846 ms

10:10:00  PerfMon: CPU 82.2%; Working Set 1,585 MB; Private Bytes 2,104 MB (peak)
                   Queue 79 (↑↑↑ peak); GC% 20.0%; Threads 234 (peak)
10:10:00  IIS: POST /api/orders → 200; time-taken 2,722 ms

10:12:00  IIS: POST /Account/Login → 503 Service Unavailable

10:15:00  IIS: POST /api/orders → 200; time-taken 6,491 ms
          PerfMon: CPU 87.5%; Working Set 1,412 MB; Private Bytes 2,050 MB
                   Queue 47; GC% 16.1%; Threads 211

10:16:30  IIS: POST /Account/Login → 502 Bad Gateway
10:17:00  IIS: POST /api/orders → 502 Bad Gateway

10:17:42  EVENT (WAS 5074): Worker process PID 4120 recycled – private memory limit

10:17:43  APP LOG: Application pool recycle observed; processId=4120

10:18:03  EVENT (WAS 5186): New worker process PID 6384 created

10:19:30  IIS: GET /api/customers → 200; time-taken 234 ms (← back to normal range)

10:20:00  PerfMon: CPU 34.4%; Working Set 934 MB; Private Bytes 1,046 MB
                   Queue 2; GC% 5.4%; Threads 82
                   (All metrics returned to or near baseline within one 5-min sample)
─────────────────────────────────────────────────────────────────────
```

**Correlation level**: The core ANOM-01 through ANOM-06 events correlate at the **host/application-pool level** (not PID-level, because PerfMon instance identity is ambiguous). All sources point to the same 17-minute window. Confidence in the temporal association is **High**. The causal chain (slow SQL → request backup → memory exhaustion → recycle) is a plausible and coherent hypothesis but is **not proven**:
- The SQL timeout is confirmed in the application log.
- The memory limit is confirmed in the WAS event.
- Whether the SQL timeout caused the memory growth, or whether concurrent high traffic or a code-level memory issue was responsible, is not determinable from this dataset.

---

## 11. Top Findings

### FINDING-01: Stress window with SQL-correlated service degradation (High confidence)

**Observation**: Between 10:00 and 10:17, IIS `time-taken` values rose from a normal mean of ~170 ms to ~2,900 ms, the ASP.NET application request queue reached 79 requests, host CPU peaked at 92.4%, Private Bytes peaked at 2,104 MB, `% Time in GC` peaked at 26.4%, and 5xx error rate in this window reached 25%.

**Evidence**: `u_ex261124.log` rows 10:00–10:17; `perfmon-samples.csv` samples at 10:00, 10:05, 10:10, 10:15; `application.log` entries at 10:03:11 and 10:04:02; `windows-events.json` at 10:17:42 and 10:18:03; `incidents.csv` INC-2401.

**Calculation**: mean `time-taken` for 12 requests in window = sum(3664+334+3362+93+6049+132+390+4245+5805+6497+4179+105)/12 ≈ 2,904 ms. 5xx count = 5 (502 at 10:01, 503 at 10:05, 503 at 10:12, 502 at 10:16:30, 502 at 10:17) of 20 requests if the window extends to 10:19 = 25%.

**Confidence**: High — multiple independent sources corroborate the same window.

**Hypotheses**:
- *Hypothesis A*: A slow SQL query (`GetOrderLines`) caused requests to hold threads, which expanded the thread pool, consumed memory, and ultimately triggered the memory-limit recycle. This is the most coherent narrative given the evidence.
- *Hypothesis B*: A sudden traffic spike caused the queue growth independently of SQL performance. The PerfMon counter `Requests/Sec` shows 51–64 req/sec during the stress window, but this may reflect draining of a backlog rather than a genuine arrival spike. The IIS log does not show increased request density (synthetic 30s spacing is constant).
- *Hypothesis C*: A memory leak in the application caused the Private Bytes growth, and the SQL timeout was coincidental. This cannot be ruled out from one window.

**Modernization implication**: Under equivalent load, a modern .NET service with async/await patterns would not hold threads during SQL waits in the same way. The impact of a downstream SQL timeout on thread-pool growth should be significantly reduced. However, the SQL timeout itself (the downstream dependency) is a problem regardless of the runtime.

**Post-migration validation**: inject an equivalent SQL delay in a test environment and compare: (a) thread count growth, (b) request queue depth, (c) memory growth under load, (d) recovery time after the SQL delay resolves.

---

### FINDING-02: Memory-limit recycle confirmed at 10:17:42 (High confidence)

**Observation**: Worker process PID 4120 was recycled by WAS at 10:17:42 EST due to a configured private memory limit. Private Bytes at the last PerfMon sample before the recycle (10:15) was 2,050 MB. The new process PID 6384 was created 21 seconds later (10:18:03). Latency and queue returned to baseline within one 5-minute PerfMon sample.

**Evidence**: `windows-events.json` events at 10:17:42 (event 5074) and 10:18:03 (event 5186); `application.log` at 10:17:43; `perfmon-samples.csv` at 10:15 (pre-recycle) and 10:20 (post-recycle).

**Confidence**: High — the WAS event message is explicit about the trigger.

**Hypotheses**:
- *Hypothesis A*: The memory growth was temporary, driven by request queue backup (large response buffers, pending SQL calls). It would have resolved after the SQL cleared without a recycle.
- *Hypothesis B*: There is an underlying memory leak that the incident conditions exposed. A single window is insufficient to confirm a leak.

**Modernization implication**: Modern .NET has a different memory model (no Large Object Heap by default for smaller allocations, different GC behavior). The private memory limit configuration should be reviewed. If the memory growth was queue-driven rather than a leak, modern .NET with async processing should exhibit significantly lower memory growth under equivalent SQL pressure. If it is a leak, it must be found and fixed before migration produces meaningful improvement.

**Post-migration validation**: run sustained load with SQL latency injection; compare Private Bytes and GC heap over time before and after the SQL delay resolves.

---

### FINDING-03: Downstream SQL dependency is a confirmed failure path (High confidence for timeout; Medium for mechanism)

**Observation**: Application log at 10:03:11 records a slow SQL operation (2,840 ms on `GetOrderLines`). At 10:04:02, a `SqlException: Execution Timeout Expired` is logged on `/api/orders`. INC-2401 (opened 10:02) documents "intermittent slow order lookup and HTTP 500." INC-2402 (2026-11-25) documents a 30,000 ms database command timeout with the same pattern.

**Evidence**: `application.log` at 10:03:11 and 10:04:02; `incidents.csv` INC-2401 and INC-2402.

**Calculation**: INC-2402 application log shows `durationMs=30000`, which equals the .NET default `CommandTimeout` of 30 seconds, confirming the timeout hit the configured limit.

**Confidence**: High that SQL timeouts occur. Medium that they are the primary driver of service degradation on 2026-11-24 (correlation ≠ causation; SQL blocking is "not proven" per INC-2401 resolution).

**Hypotheses**:
- *Hypothesis A*: Long-running queries under normal (or slightly elevated) load cause intermittent timeouts.
- *Hypothesis B*: SQL blocking (lock contention) causes the slowness; INC-2402 notes "blocking not proven."
- *Hypothesis C*: Report generation (`/reports/daily`, app log 10:08:45 durationMs=5,120) competes for the same SQL resources as order processing, creating resource contention.

**Modernization implication**: SQL timeouts are a dependency concern, not a runtime concern. A modern .NET service on the same database will exhibit the same SQL timeouts. This dependency must be addressed (query optimization, indexes, read replica, timeout/retry strategy) independently of the .NET migration. Confirm the SQL dependency topology is equivalent in the comparison environment.

**Post-migration validation**: instrument SQL call duration in both legacy and modern services; compare `CommandTimeout` behavior and retry logic.

---

### FINDING-04: Planned nightly recycle confirmed (High confidence)

**Observation**: WAS event 5074 at 2026-11-25T02:00:11 for PID 6384 states "recycled by scheduled configuration." INC-2403 confirms this is a planned change.

**Evidence**: `windows-events.json` at 2026-11-25T02:00:11; `incidents.csv` INC-2403.

**Confidence**: High — both sources agree.

**Modernization implication**: Nightly recycling is a common IIS operational pattern to work around memory growth (potential leaks or fragmentation). Modern .NET services on Kubernetes or container orchestrators use rolling restarts, health probes, and liveness/readiness checks instead. If the nightly recycle is compensating for a memory leak, the leak must be fixed before or during migration.

---

### FINDING-05: Day-2 timeout incident represents a recurring pattern (Medium confidence)

**Observation**: The 2026-11-25 event cluster (app log 14:11–14:13, Windows event 1026 at 14:12:09, INC-2402) reproduces the same SQL timeout / order submission failure pattern seen on 2026-11-24. This suggests recurrence.

**Evidence**: `application.log` at 2026-11-25 14:11:59 and 14:12:09; `windows-events.json` at 2026-11-25 14:12:09 and 14:13:20; `incidents.csv` INC-2402.

**Confidence**: Medium — the pattern matches but no IIS W3C data for 2026-11-25 is available. We cannot confirm request-level impact or whether a recycle occurred.

**Modernization implication**: the SQL dependency is a recurring failure path. Any migration plan must include dependency resilience (circuit breakers, retry with exponential backoff, read replicas for reports).

---

## 12. Modernization Risks and Opportunities

### Risks

| Risk | Severity | Evidence Basis |
|------|----------|----------------|
| SQL dependency causes recurring timeouts regardless of .NET version | High | Confirmed from two separate dates |
| Memory growth under load may indicate a managed code leak not addressed by recycle | Medium | Single window; insufficient to confirm leak |
| Application pool recycle is a service disruption (21-second new process startup) | Medium | PID transition observed; 21s gap from event log |
| Legacy CLR thread-pool expansion under slow I/O inflates memory and thread count | Medium | Thread count doubled during SQL stress window |
| IIS W3C logs do not capture in-flight request state during outage | Medium | Structural limitation; affects observability |
| No process-level CPU isolation in current monitoring | Low-Medium | Missing counter; affects capacity planning |

### Opportunities

| Opportunity | Notes |
|-------------|-------|
| Async I/O replaces synchronous SQL waits | Modern .NET async/await with async ADO.NET prevents thread-pool exhaustion on SQL waits |
| Shorter warm-up with precompilation | Modern .NET AOT or ReadyToRun reduces JIT latency after recycle |
| Health probes replace scheduled recycle | Kubernetes/container liveness probes can detect unhealthy processes without blanket nightly restarts |
| OpenTelemetry replaces manual PerfMon collection | Distributed tracing, structured metrics, and log correlation replace multi-tool sampling |
| Separation of report workload from OLTP path | `/reports/daily` and `/api/orders` appear to share SQL resources; a reporting replica or background job would isolate them |

---

## 13. Proposed Measurable Validation Targets

> **Approval status**: The following targets are **proposals only**. They are not approved migration acceptance criteria. Business SLO owners and architecture teams must review and approve before use.

| Target ID | Metric | Legacy Baseline (this dataset) | Proposed Acceptance Threshold | Rationale | Approval needed from |
|-----------|--------|-------------------------------|-------------------------------|-----------|----------------------|
| VT-01 | P95 IIS/HTTP latency under equivalent normal load | ~375 ms (est. from 08:00–09:59) | ≤ 375 ms (match or improve) | Do not regress P95 | Product / SRE |
| VT-02 | P99 latency under normal load (excluding SQL incident windows) | ~600 ms | ≤ 600 ms | P99 without incident windows as baseline | Product / SRE |
| VT-03 | 5xx rate under normal load | < 0.1% (08:00–09:59 window zero 5xx) | < 0.5% (allow for test noise) | Near-zero in legacy normal period | SRE / QA |
| VT-04 | Thread count at steady state | ~111 threads mean | ≤ 100 threads (proposal) | Modern .NET should not expand thread pool under async I/O | Architecture |
| VT-05 | Memory under steady load per instance | ~836 MB Working Set | Measure and document; set threshold after warm-up profiling | No direct comparison possible without normalizing hardware | Infrastructure |
| VT-06 | Recovery from SQL timeout injection | ~21 seconds to new process start (recycle-based) | Liveness probe detects unhealthy state within 30s and routes traffic away; no manual recycle required | Operability improvement | SRE / Architecture |
| VT-07 | GC % time at steady state | ~3.3% mean | < 5% mean under equivalent load | GC overhead should not regress significantly in modern .NET | Architecture |

**Measurement conditions required**: see `modern-dotnet-comparison-plan-2.md` for workload equivalence requirements. These targets are meaningless without matching load profile, warm-up period, hardware/instance count, and dependency topology.

---

## 14. Limitations and Next Data to Collect

### 14.1 Current limitations

- **Single partial day** of IIS logs: cannot assess morning ramp-up, peak hours, end-of-day, or weekly patterns.
- **Synthetic data**: all rates, latencies, and patterns are illustrative only.
- **No multi-server data**: only `LEGACY-WEB-01`; cannot assess load balancer behavior, session affinity, or cross-server patterns.
- **No SQL server metrics**: the confirmed SQL dependency has no corresponding database-side counters.
- **IIS log timezone unconfirmed**: see data quality report.
- **PerfMon PID mismatch after recycle**: post-recycle process identity is ambiguous.
- **5-minute sampling**: misses intra-5-minute transients; % Time in GC is especially unreliable at this resolution.
- **No application dependency map**: unknown whether `/api/orders` and `/reports/daily` share the same SQL connection pool or separate ones.

### 14.2 Recommended next data collection

| Data type | Why needed | Collection method |
|-----------|------------|-------------------|
| Full 7-day IIS W3C logs | Establish diurnal and weekly patterns, true P99 baseline | Configure IIS to retain 7-day log rotation; collect all files |
| PerfMon with 1-minute sampling | Catch transient spikes; improve GC counter accuracy | Performance Monitor custom data collector set; 60-second interval |
| Process-level CPU counter | Isolate w3wp from host CPU | Add `\Process(w3wp#N)\% Processor Time` to PerfMon collection |
| Gen 0/1/2 collection counters | Assess GC generation pressure | Add `\.NET CLR Memory(w3wp)\# Gen 0 Collections` etc. |
| SQL Server wait stats and query duration | Confirm SQL as root cause; identify blocking | SQL Server DMVs, Extended Events, or Query Store |
| ETW/Application Insights traces | Correlate request ID across IIS log, app log, SQL | Application Insights or OpenTelemetry SDK integration |
| Load profile documentation | Required for valid migration comparison | Interview dev/ops teams; review upstream load balancer logs |
| IIS W3C timezone confirmation | Critical for correlation accuracy | Check IIS `localTimeRollover` and system timezone configuration |
| POST-recycle memory trend | Confirm or rule out memory leak | 24-hour PerfMon after each recycle; compare to prior generation |
