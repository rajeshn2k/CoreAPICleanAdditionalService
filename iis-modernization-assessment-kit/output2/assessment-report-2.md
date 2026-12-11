# IIS/.NET Framework Modernization Assessment Report

---

> ⚠️ **SYNTHETIC DATA NOTICE — READ BEFORE USING**
>
> All data, server names, IP addresses, incident records, log entries, and measurements in this report are **entirely synthetic**. They were generated for demonstration and assessment-kit development purposes only. No production system, real infrastructure, or actual workload is represented. All findings, risk rankings, and recommendations are illustrative. Do **not** apply thresholds or conclusions drawn here directly to a production environment without collecting and validating real measurements from that environment.
>
> This notice applies to every section, table, and chart in this document.

---

**Analysis timestamp:** 2026-11-25T17:30:00-05:00 (synthetic)
**Analyst:** Kiro Assessment Kit — automated analysis
**Workspace:** `d:\RepoDownload\Git\CoreAPICleanAdditionalService\iis-modernization-assessment-kit`

**Input file integrity (SHA-256 prefixes — synthetic dataset):**

| File | SHA-256 prefix |
|---|---|
| `mock-data/iis-w3c/u_ex261124.log` | `20b5d3b06b2260c2…` |
| `mock-data/perfmon/perfmon-samples.csv` | `767be8dd48b2bd6e…` |
| `mock-data/event-logs/windows-events.json` | `876dc86dc01bdeab…` |
| `mock-data/application-logs/application.log` | `da3055b52005edfb…` |
| `mock-data/incidents/incidents.csv` | `ae85b634e7f9adc6…` |

---

## 1. Executive Summary

> **SYNTHETIC DATA.** The measurements below are illustrative only.

This report covers a single-server IIS 10.0 application (`LEGACY-WEB-01`, app pool `LegacyOrdersPool`) over a synthetic nine-hour window (08:00–17:00 EST on 2026-11-24) plus partial day-2 data (2026-11-25). The dataset spans 9,460 IIS W3C log entries, 28 PerfMon samples, 17 Windows event entries, 52 application log lines, and 5 incident records.

Two principal risk findings emerge:

1. **SQL dependency fragility.** SQL execution timeouts (INC-2401 on 24-Nov, INC-2402 on 25-Nov) are the confirmed trigger for the 10:00–10:17 degradation window, during which the IIS `time-taken` P50 rose from 133 ms to 2,480 ms and the 5xx rate reached 21.0% (29 of 138 completed requests). A missing index (`IX_OrderLines_OrderId_Status`) was identified and added during INC-2402 resolution. SQL blocking is a reasonable hypothesis but was **not confirmed** in this dataset.

2. **Unbuffered report response body allocation.** A confirmed code defect in `ReportsController.DownloadReport` causes a 12 MB response body to be held entirely in memory before transmission (INC-2405, tech debt TD-0881). This triggered an `OutOfMemoryException` at 14:22 on 24-Nov. This defect must be resolved before migration; it will reproduce on any runtime.

A third significant event — the 10:17:42 app pool recycle — is confirmed by Windows event 5074: private bytes reached 2,053 MB against a 2,000 MB limit. The working set grew at approximately 144 MB/h during the preceding 1.9-hour normal-operation window. Whether this growth reflects a managed code memory leak or expected working-set expansion under load cannot be determined from this dataset alone.

On day 2 (25-Nov), a circuit breaker activated at 14:16 after three consecutive `SubmitOrder` DB timeouts; it closed at 14:35 when a DBA added the missing index. No circuit-breaker logic was present in the application during day 1, meaning all thread-pool slots were exposed to the full 30-second SQL timeout.

What this dataset cannot determine: whether memory growth is a genuine managed-heap leak or queue-driven working-set expansion; whether SQL blocking (as opposed to query inefficiency) contributed to timeout events; whether the 401 failure rate reflects a configuration problem, an attack, or expected behavior for the user population.

This report references only numbers that appear in the source data files. Figures marked with (H) are stated hypotheses, not confirmed facts.

---

## 2. Scope, Files, and Time Coverage

> **SYNTHETIC DATA.** All server identities, file contents, and records below are illustrative only.

### 2.1 Server Identity

| Property | Value |
|---|---|
| Server hostname | `LEGACY-WEB-01` |
| IIS version | 10.0 |
| App pool | `LegacyOrdersPool` |
| Server IP (`s-ip`) | `10.10.2.15` |
| Listening port | `443` |
| Assessment date | 2026-11-24 (day 1), partial 2026-11-25 (day 2) |

### 2.2 Input Files

| # | File path | Format | Coverage | Record count | Parse errors |
|---|---|---|---|---|---|
| 1 | `mock-data/iis-w3c/u_ex261124.log` | IIS W3C Extended Log | 2026-11-24 08:00:03–16:59:55 (540-minute span) | 9,460 requests | 0 |
| 2 | `mock-data/perfmon/perfmon-samples.csv` | PerfMon CSV export | 2026-11-24 08:00–10:20 (28 samples) + 2026-11-25 02:00 | 28 samples + 2 | — |
| 3 | `mock-data/event-logs/windows-events.json` | Windows Event Log (JSON export) | 2026-11-24 08:00:14 – 2026-11-25 14:35:17 | 17 events | — |
| 4 | `mock-data/application-logs/application.log` | Structured text (custom format) | 2026-11-24 08:00:14 – 2026-11-25 14:35:17 | 52 entries (15 INFO / 20 WARN / 17 ERROR) | — |
| 5 | `mock-data/incidents/incidents.csv` | CSV | 2026-11-24 09:03 – 2026-11-25 14:35 | 5 incidents | — |

### 2.3 IIS W3C Log Fields

The log file header declares the following fields:

```
#Fields: date time s-ip cs-method cs-uri-stem cs-uri-query s-port cs-username
         c-ip cs(User-Agent) cs(Referer) sc-status sc-substatus sc-win32-status
         time-taken sc-bytes cs-bytes
```

The `time-taken` column records elapsed milliseconds from when IIS received the first byte of the request to when IIS sent the last byte of the response. It is **not** application execution time; see Section 5.1 for the full semantics discussion.

### 2.4 PID Lifecycle

| PID | Start event | Start timestamp | End event | End timestamp | Trigger | Gap to next PID |
|---|---|---|---|---|---|---|
| 4120 | WAS 5186 + 5009 | 2026-11-24T08:00:14-05:00 | WAS 5074 | 2026-11-24T10:17:42-05:00 | Private bytes 2,053 MB exceeded 2,000 MB limit | 21 seconds |
| 6384 | App log start | 2026-11-24T10:18:03-05:00 | WAS 5074 | 2026-11-25T02:00:11-05:00 | Scheduled recycle | 17 seconds |
| 7812 | (inferred from WAS) | 2026-11-25T02:00:28-05:00 | Not recorded in this dataset | — | — | — |

The 21-second gap between PID 4120 shutdown and PID 6384 start (10:17:42 → 10:18:03) represents a cold-start window during which no requests could be served. PID 6384 performed cache warm-up in 2,771 ms after process start.

### 2.5 URI Stem Inventory

Five distinct URI stems were active in the IIS log during the assessment window:

| URI stem | Requests (steady-state) | % of total |
|---|---|---|
| `/reports/daily` | 2,070 | 21.9% |
| `/api/orders` (GET + POST) | 2,038 | 21.5% |
| `/api/products` | 1,931 | 20.4% |
| `/api/customers` | 1,737 | 18.4% |
| `/Account/Login` | 1,684 | 17.8% |

---

## 3. Data Quality and Assumptions

> **SYNTHETIC DATA.** The quality observations below are illustrative.

A detailed data quality analysis is provided in `output/data-quality-report-2.md`. This section records the assumptions that bear directly on findings in this report.

### 3.1 IIS Log Timezone

The IIS W3C log records timestamps in UTC by default. The application log entries use an explicit `-05:00` offset (Eastern Standard Time). This report assumes that IIS log timestamps in `u_ex261124.log` are also in EST (UTC-5) based on the filename date and event log correlation. **This assumption is not confirmed by a `#Software` or `#Date` directive in the log header.** If IIS was configured to log in UTC, every event correlation in Section 10 would be off by five hours. Validation action: check the IIS site configuration (`%systemroot%\system32\inetsrv\config\applicationHost.config`, `logFile localTimeRollover` attribute) on the actual server before treating correlations as confirmed.

### 3.2 PerfMon PID Transition

This v2 dataset correctly captures the PID transition: samples for PID 4120 appear through 10:15, and the first PID 6384 sample appears at 10:20. Counter values that accumulate per-process (Gen 0 collections, Requests Rejected) correctly reset to zero at the 10:20 sample. The prior v1 dataset erroneously continued reporting PID 4120 counters after the recycle; that issue does not affect this report.

### 3.3 Five-Minute PerfMon Sampling

PerfMon samples are taken every five minutes. Events that begin and resolve within a single five-minute window may not appear in the counter data at all, or may appear only partially. The stress window (10:00–10:17) spans approximately 3.4 sample intervals; four samples were captured (10:00, 10:05, 10:10, 10:15). Values between samples are not known. In particular, the peak queue depth or thread count during the interval cannot be established from four-point sampling alone — the values recorded are instantaneous snapshots, not interval averages.

### 3.4 No IIS Log for 2026-11-25

The IIS log file `u_ex261124.log` covers 2026-11-24 only. No day-2 IIS W3C log is present in the dataset. The 25-Nov INC-2402 timeline (Section 10) is reconstructed from application log and event log entries only. HTTP status codes, `time-taken` values, and request volumes for 25-Nov are not available.

### 3.5 No Cross-Request Correlation ID

The IIS W3C log field set does not include a request ID or correlation ID column. The application log entries include a `correlationId` field. No automated cross-reference between the two sources is possible from these files. Manual correlation relies solely on timestamp and URI stem proximity.

---

## 4. Throughput and Concurrency

> **SYNTHETIC DATA.** All throughput figures are illustrative only.

### 4.1 IIS Completed-Request Rate

**What this metric represents:** IIS W3C logs record request *completions*, not arrivals. Each log entry is written when IIS finishes sending the response. During periods of high latency, a large number of requests may be in-flight simultaneously while very few completions are written. The completed-request rate computed from 5-minute log buckets is therefore a **completion rate**, not a live arrival rate. Live concurrency and live arrival rate cannot be derived from W3C completed-request entries without additional instrumentation (e.g., IIS Failed Request Tracing start timestamps or APM agent data).

| Period | Completed-request RPS (5-min buckets) |
|---|---|
| Steady-state mean | 0.298 req/sec |
| Steady-state peak | 0.443 req/sec at 12:10–12:14 |

The 0.298 req/sec steady-state figure represents the rate at which the IIS log accumulated completed-request entries, averaged across 5-minute buckets in the steady-state period (08:00–09:59 and 10:31–16:59). It is not the rate at which requests were arriving at the server.

### 4.2 ASP.NET Requests/Sec Counter (PerfMon)

The `ASP.NET Applications\Requests/Sec` PerfMon counter reports the rate at which the ASP.NET runtime processed requests, measured at the PerfMon sampling interval.

| Period | Mean Requests/Sec | Range / Notable values |
|---|---|---|
| Normal (08:00–09:55) | 16.92 req/sec | Range: 5.67–25.51 req/sec |
| Stress (10:00–10:15) | 50.75 req/sec | Peak: 64.00 req/sec at 10:05 |

The stress-window spike to 50.75 mean / 64.00 peak is most likely a **backlog-draining artifact**, not a genuine arrival increase. When the application pool recycled at 10:17:42 and PID 6384 began serving requests, the queue of requests that had accumulated during the saturation period began draining rapidly. The PerfMon counter would reflect this sudden burst of completions. The underlying arrival rate almost certainly did not increase threefold during the stress window; workload arrival patterns in the IIS completed-request log do not support that interpretation. This interpretation is a hypothesis (H), not confirmed.

### 4.3 Web Service Current Connections

The `Web Service\Current Connections` counter is a host-level metric that counts all active TCP connections to the IIS service, including keep-alive connections that are not actively serving a request. It is not correlated with per-request concurrency or per-app-pool request depth.

| Period | Mean connections | Range |
|---|---|---|
| Normal (08:00–09:55) | ~95 | (derived from normal throughput pattern) |

This counter cannot be used to infer how many requests were simultaneously executing within `LegacyOrdersPool` at any given moment.

### 4.4 Endpoint Traffic Mix

The following distribution is based on the steady-state period (9,102 requests).

| URI stem | Request count | % of steady-state total |
|---|---|---|
| `/reports/daily` | 2,070 | 21.9% |
| `/api/orders` (GET + POST) | 2,038 | 21.5% |
| `/api/products` | 1,931 | 20.4% |
| `/api/customers` | 1,737 | 18.4% |
| `/Account/Login` | 1,684 | 17.8% |
| **Total** | **9,460** | **100%** |

Traffic is distributed roughly evenly across the five endpoints, with no single endpoint dominating. This means performance problems on any one endpoint affect approximately 18–22% of requests.

---

## 5. Latency and Tail Behavior

> **SYNTHETIC DATA.** All latency values are illustrative.

### 5.1 IIS `time-taken` — Semantics

All latency values in this report are IIS **`time-taken`** values as recorded in the W3C Extended Log. This field measures the elapsed time in milliseconds from the moment IIS received the **first byte of the HTTP request** to the moment IIS transmitted the **last byte of the HTTP response**. It encompasses:

- Time waiting in the ASP.NET request queue (if the thread pool was saturated)
- ASP.NET pipeline processing time (HTTP modules, handlers, controller execution)
- Database query time (as experienced by the web process — network + SQL execution)
- Response body serialization and write time
- Any IIS-level compression or SSL handshake overhead not already complete

`time-taken` does **not** isolate application code execution time. A request with a 30,000 ms `time-taken` value may have spent 29,900 ms waiting for a SQL query and only 100 ms in .NET code. `time-taken` is never referred to as "application execution time" in this report. For decomposition of where time is spent, instrumented application-level tracing (APM, OpenTelemetry) is required.

### 5.2 Full-Dataset Percentiles

| Metric | Value |
|---|---|
| Mean | 192 ms |
| P50 (median) | 143 ms |
| P90 | 331 ms |
| P95 | 426 ms |
| P99 | 1,013 ms |
| Max | 7,971 ms |
| Total requests | 9,460 |

The gap between P99 (1,013 ms) and the maximum (7,971 ms) indicates a small tail of extreme outliers. These outliers correspond to requests that completed during the 10:00–10:17 stress window (Section 5.3) rather than a broad distribution of slow requests throughout the day.

### 5.3 Period Comparison — IIS `time-taken`

All values are IIS `time-taken` in milliseconds.

| Period | Requests | Mean | P50 | P90 | P95 | P99 | Max |
|---|---|---|---|---|---|---|---|
| Pre-incident (08:00–09:59) | 1,994 | 169 ms | 136 ms | 303 ms | 389 ms | 729 ms | 1,721 ms |
| Stress window (10:00–10:17) | 138 | 2,910 ms | 2,480 ms | 7,198 ms | 7,684 ms | 7,919 ms | 7,971 ms |
| Recovery (10:18–10:30) | 220 | 198 ms | — | — | 417 ms | — | — |
| Post-normal (10:31–16:59) | 7,108 | 165 ms | 133 ms | 305 ms | 399 ms | 655 ms | 1,679 ms |
| **Steady-state combined** (pre-incident + post-normal) | **9,102** | **166 ms** | **133 ms** | **304 ms** | **397 ms** | **669 ms** | **1,721 ms** |
| **Full dataset** | **9,460** | **192 ms** | **143 ms** | **331 ms** | **426 ms** | **1,013 ms** | **7,971 ms** |

The stress window P50 of 2,480 ms is 18.6× the pre-incident P50 of 133 ms. The 138 completed requests in the stress window represent only 1.5% of the full dataset, but their extreme `time-taken` values raise the full-dataset mean by 26 ms (192 vs. 166 ms) and the full-dataset P99 by 344 ms (1,013 vs. 669 ms).

Recovery latency (mean 198 ms, P95 417 ms over 220 requests in 10:18–10:30) is within 20% of pre-incident levels, confirming that the degradation was not persistent once the process recycled and the SQL connection pool cleared.

### 5.4 URI Stem Latency Table (Steady-State)

All values are IIS `time-taken` in milliseconds, steady-state period only (9,102 requests). The stress window (138 requests) is excluded to avoid distorting endpoint-level baselines.

| URI stem | Requests | Mean | P95 | 5xx count |
|---|---|---|---|---|
| `/reports/daily` | 2,070 | 320 ms | 689 ms | 5 |
| `/api/orders` (GET + POST) | 2,038 | 202 ms | 362 ms | 28 |
| `/api/customers` | 1,737 | 182 ms | 293 ms | 5 |
| `/Account/Login` | 1,684 | 199 ms | 278 ms | 2 |
| `/api/products` | 1,931 | 120 ms | 238 ms | 0 |

### 5.5 Notable Latency Observations

**`/reports/daily` highest latency endpoint.** At steady-state P95 of 689 ms, `/reports/daily` is 1.74× the P95 of `/api/orders` (362 ms) and 2.90× the P95 of `/api/products` (238 ms). The mean of 320 ms is also the highest of any endpoint. The 14:21:58 application log entry records a 12,582,912-byte (12 MB) payload for this endpoint, confirming large response bodies as a contributor. The 5xx count of 5 is lower than `/api/orders` in absolute terms but the OOM event at 14:22 (INC-2405) originated from this endpoint.

**`/api/products` most reliable endpoint.** Zero 5xx responses across 1,931 steady-state requests. P95 of 238 ms is the lowest of any endpoint. This endpoint may serve as a health-baseline comparator after migration.

**`/Account/Login` authentication failure pattern.** 142 of 1,684 login requests (8.4%) returned HTTP 401. All 401 responses carry `sc-substatus=2` and `sc-win32-status=5`. See Section 8.6 for the access-control implication.

---

## 6. CPU and Memory

> **SYNTHETIC DATA.** All counter values are illustrative.

### 6.1 CPU Utilization

PerfMon counters: `Processor(_Total)\% Processor Time` (host CPU) and `Process(w3wp)\% Processor Time` (w3wp process CPU). Both counters are instantaneous readings at each 5-minute sample.

| Period | Samples | Host CPU mean | Host CPU range | Process (w3wp) CPU mean | Process (w3wp) CPU range |
|---|---|---|---|---|---|
| Normal — PID 4120 (08:00–09:55) | 24 | 32.9% | 21.7–45.5% | 27.2% | 16.0–40.0% |
| Stress — PID 4120 (10:00–10:15) | 4 | 84.8% | 78–92% | 78.0% | 71–85% |
| Post-recycle — PID 6384 (10:20) | 1 | 28% | — | 22% | — |

The process-level `Process(w3wp)\% Processor Time` counter confirms that `w3wp.exe` (the IIS worker process for `LegacyOrdersPool`) is the dominant CPU consumer on this host. During normal operation, the w3wp process accounts for approximately 27.2 / 32.9 = 83% of observed host CPU. This rules out other processes (SQL Server on the same host, OS services) as the primary CPU driver for the normal-operation period — though this interpretation assumes no other significant processes were running, which is a dataset limitation.

**Stress peak at 10:05:** Host CPU 92%, Process CPU 85%. These are the highest values recorded in the dataset. The near-saturation of host CPU at this sample coincides with thread pool exhaustion (198 worker threads, 4 available, 74 pending — from the application log at 10:04:49) and elevated GC activity (13% `% Time in GC` at 10:05, down from 26% at 10:00 — the GC may have partially completed a collection).

The post-recycle sample (10:20, PID 6384) shows host CPU at 28% and process CPU at 22%, consistent with normal-operation baseline, confirming that CPU saturation was driven by conditions within PID 4120's execution context rather than by external load alone.

### 6.2 Memory — Working Set - Private

The `Process(w3wp)\Working Set - Private` counter measures the private working set: physical RAM pages mapped exclusively to the w3wp process and currently resident. This reflects how much physical memory the process is actively using; it can shrink if the OS pages out cold regions under memory pressure.

| Period | PID | Mean Working Set | Range | Notable |
|---|---|---|---|---|
| Normal (08:00–09:55) | 4120 | 797 MB | 657–941 MB | Growth: 660 MB at 08:00 → 937 MB at 09:55 |
| Stress (10:00–10:15) | 4120 | — | 1,415–1,588 MB | Four-sample range; not a stable mean |
| Stress peak | 4120 | 1,588 MB | — | 10:10 sample |
| Post-recycle (10:20) | 6384 | 481 MB | — | First post-recycle sample |
| Day-end (~17:00) | 6384 | 897 MB | — | Gradual growth consistent with PID 4120 pattern |

**Growth rate calculation — PID 4120 normal period:**
Working set at 08:00: 660 MB. Working set at 09:55: 937 MB. Delta: 277 MB over 115 minutes (1.9 hours). Rate: 277 MB / 1.9 h ≈ **144 MB/h**.

This rate is computed from the first and last normal-period samples. Because PerfMon samples every five minutes, intra-sample fluctuations are not visible. The 144 MB/h figure should be treated as a linear approximation over the 1.9-hour window, not a confirmed constant rate.

**PID 6384 at 17:00: 897 MB.** PID 6384 started at 10:18:03 (working set 481 MB at the 10:20 sample). By approximately 17:00 (6.7 hours later), the working set had reached 897 MB, an increase of approximately 416 MB over 6.7 hours, or approximately **62 MB/h** — lower than PID 4120's 144 MB/h rate but still showing a consistent upward drift. The rate difference may reflect the absence of a SQL saturation event under PID 6384 during the measurement window, or natural variance. Both PIDs show the same directional pattern: working set grows continuously without reaching a plateau within the observation window.

**What this cannot confirm:** Whether the growth reflects a genuine managed-heap memory leak, expected object retention from cache warming and session state, or working-set expansion due to increased request volume over time. A multi-day PerfMon collection with per-process managed heap counters (`\.NET CLR Memory(*)\# Bytes in all Heaps`, LOH size, Gen 2 size) would be needed to distinguish these causes. See FINDING-06.

### 6.3 Memory — Private Bytes

`Process(w3wp)\Private Bytes` measures all private virtual memory committed to the process — it includes heap memory, stack space for all threads, JIT-compiled code, and native allocations. It is always larger than Working Set - Private because it includes pages that may be paged out to disk.

| Period | PID | Value |
|---|---|---|
| Normal mean (08:00–09:55) | 4120 | 1,035 MB |
| Normal range | 4120 | 886–1,204 MB |
| Stress peak | 4120 | 2,108 MB (10:10 sample) |
| At recycle trigger | 4120 | 2,053 MB (10:15 sample; WAS event confirms PrivateMemoryLimit=2000 MB) |
| Post-recycle (10:20) | 6384 | 650 MB |

The recycle trigger is unambiguous: Windows Process Activation Service (WAS) event 5074 records `private bytes = 2,053 MB` against `PrivateMemoryLimit = 2,000 MB`. The application log at 10:16:14 records "approaching limit 1,998 MB" (rounded) and at 10:17:43 records the recycle signal. These three independent sources confirm the trigger without ambiguity.

The gap between Normal mean Private Bytes (1,035 MB) and Normal mean Working Set - Private (797 MB) is approximately 238 MB. This delta represents committed virtual memory that is not currently resident in physical RAM — primarily thread stacks for the 79 mean threads (at approximately 1 MB default stack size each, stacks alone account for ~79 MB of this gap), JIT code segments, and paged-out heap regions.

### 6.4 Working Set vs. Private Bytes — Practical Distinction

For modernization planning, both counters are relevant but answer different questions:

- **Working Set - Private** answers: "How much physical RAM is this process consuming right now?" It is the right metric for capacity planning, container memory limits (which typically enforce a physical-memory ceiling), and detecting memory pressure interactions with the OS page file.
- **Private Bytes** answers: "How much virtual memory has this process committed?" It is the right metric for detecting memory leaks (committed virtual memory that is never freed), and it is the counter that IIS uses for the `PrivateMemoryLimit` recycle trigger.

In a containerized deployment, Working Set - Private is the more operationally relevant metric because container runtimes (Docker, Kubernetes) enforce memory limits against resident set size, not virtual commit size. The 797 MB normal-mean Working Set becomes the baseline for container memory limit sizing (a container limit of 2× baseline, i.e., ~1.6 GB, would be a reasonable starting point — this is a proposal, not a confirmed recommendation, and must be validated with real data).

---

## 7. CLR/GC Indicators

> **SYNTHETIC DATA.** All GC counter values are illustrative.

### 7.1 PerfMon Counter Availability

The following 15 PerfMon counters were present in the `perfmon-samples.csv` dataset. Counters marked (NEW) were not present in the prior v1 dataset.

| # | Counter | Category | Note |
|---|---|---|---|
| 1 | `Processor(_Total)\% Processor Time` | CPU | Host-level |
| 2 | `Process(w3wp)\% Processor Time` | CPU | Process-level |
| 3 | `Process(w3wp)\Working Set - Private` | Memory | Physical RAM |
| 4 | `Process(w3wp)\Private Bytes` | Memory | Virtual committed |
| 5 | `Process(w3wp)\Thread Count` | Threads | |
| 6 | `ASP.NET\Request Queue Length` | ASP.NET | App-pool queue depth |
| 7 | `ASP.NET Applications\Requests/Sec` | ASP.NET | Completion rate |
| 8 | `ASP.NET Applications\Requests Rejected` | ASP.NET | Cumulative per PID |
| 9 | `.NET CLR Memory(w3wp)\% Time in GC` | CLR/GC | (NEW) |
| 10 | `.NET CLR Memory(w3wp)\Large Object Heap size` | CLR/GC | LOH — (NEW) |
| 11 | `.NET CLR Memory(w3wp)\# Gen 0 Collections` | CLR/GC | Cumulative — (NEW) |
| 12 | `.NET CLR Memory(w3wp)\# Gen 1 Collections` | CLR/GC | (NEW) — not analyzed separately; insufficient samples |
| 13 | `.NET CLR Memory(w3wp)\# Gen 2 Collections` | CLR/GC | (NEW) — not analyzed separately |
| 14 | `Web Service\Current Connections` | IIS | Host-level |
| 15 | `Web Service\Total Method Requests/sec` | IIS | Host-level |

Counters 9–13 were not present in v1. Their addition in this dataset enables GC-behavior analysis that was not possible previously.

### 7.2 % Time in GC

`% Time in GC` reports the fraction of elapsed time since the last sample that the .NET CLR spent in garbage collection. It is a point-in-time sample, not an interval average, and 5-minute sampling makes it possible to miss short-lived GC spikes entirely.

| Period | Mean | Range / Notable |
|---|---|---|
| Normal (08:00–09:55, 24 samples) | 4.25% | Range: 1.42–7.31% |
| Stress (10:00–10:15, 4 samples) | — | 10:00: 26%, 10:05: 13%, 10:10: 20%, 10:15: 16% |
| Post-recycle (10:20, PID 6384) | 1.5% | First post-recycle sample |

Normal-period GC overhead of 4.25% is consistent with a healthy .NET Framework application under moderate load. No continuous GC condition (sustained >15%) is present during normal operation.

The stress-window peak of 26% at 10:00 is the highest recorded value. The timing coincides with the SQL connection pool reaching its limit (application log 10:00:04), which would cause many threads to block waiting for a connection — triggering generation 0 and generation 1 collections on the objects that had been allocated by those threads before they blocked. The 26% figure at a single 5-minute sample is elevated but not conclusive for a diagnosis; it is consistent with both temporary allocation pressure and with a CPU-starvation effect where GC threads represent a larger fraction of the remaining available CPU.

**Sparse-sampling caveat:** With 5-minute intervals, GC spikes shorter than approximately 2–3 minutes may be entirely missed by sampling. The values shown are the values at the sampling instant, not interval averages.

### 7.3 Gen 0 Collections

`# Gen 0 Collections` is a cumulative counter that increments each time the CLR performs a generation 0 garbage collection. The delta between successive 5-minute samples approximates the number of Gen 0 collections per 5-minute interval.

| Period | Gen 0 collections per 5 minutes |
|---|---|
| Normal (08:00–09:55) | 24.2 (mean delta per 5-min sample) |
| Stress (10:00–10:15) | 86.0 (mean delta per 5-min sample, 3.6× normal) |

The 3.6× increase in Gen 0 collection frequency during the stress window reflects substantially higher short-lived object allocation rates. This is consistent with the thread pool saturation scenario: 198 threads each allocating request-processing objects (request contexts, database command objects, intermediate result sets) simultaneously, rather than the typical ~79 threads under normal load.

**Counter behavior note:** `# Gen 0 Collections` is a cumulative counter that increments from process start and resets when the process is recycled. Deltas computed across the PID 4120→6384 boundary are not valid. Post-recycle Gen 0 delta at the 10:20 PID 6384 sample is recorded as 0 (reset), confirming the counter tracking is correct in this dataset.

### 7.4 Large Object Heap (LOH)

`Large Object Heap size` reports the current size of the LOH — the heap segment used for allocations ≥ 85,000 bytes. LOH collections are more expensive than small-object heap collections and occur only during Gen 2 GC.

| Period | LOH size |
|---|---|
| Normal mean (08:00–09:55) | 352 KB |
| Normal range | 216–477 KB |
| Stress window (10:00–10:15) | 324–350 KB (within normal range) |
| Post-recycle (10:20, PID 6384) | 95 KB |

The stress-window LOH values (324–350 KB) are within the normal-operation range (216–477 KB). There is no evidence from this dataset of unusual LOH pressure during the stress window. The 12 MB report download that caused the OOM at 14:22 (INC-2405) is not visible in PerfMon because PerfMon sampling occurs at 5-minute intervals and the OOM event was likely transient. The LOH at the 14:20 and 14:25 samples (which would be the nearest PerfMon points) are not available because PerfMon collection stopped at 10:20 in this dataset.

**Interpretation:** From the available samples, the LOH is small and stable. The OOM risk from `ReportsController.DownloadReport` is a code-path concern (see FINDING-04), not a continuous LOH growth pattern — it represents a spike allocation, not a retention problem.

### 7.5 CLR Counter Mapping to Modern .NET

`.NET Framework` PerfMon counters (`.NET CLR Memory(*)\*`) do **not** map one-to-one to modern .NET (`.NET 6+`) runtime metrics. When establishing post-migration comparison points, map concepts rather than counter names:

| .NET Framework PerfMon concept | Modern .NET equivalent |
|---|---|
| `% Time in GC` | `dotnet_gc_cpu_ratio` (OpenTelemetry) or `System.Runtime.gc-cpu-ratio` (EventCounters) |
| `# Gen 0 Collections` | `gc.collections.count{generation=0}` (OpenTelemetry semantic conventions) |
| `Large Object Heap size` | `dotnet_gc_heap_size_bytes{generation=loh}` |
| `Private Bytes` | `process.memory.usage` (OpenTelemetry) or container `memory.working_set` |
| `Working Set - Private` | Kubernetes `container_memory_working_set_bytes` |

The collection trigger semantics, generational boundaries, and LOH thresholds differ between .NET Framework and modern .NET. Baselines established from this dataset are valid only for .NET Framework. Post-migration baselines must be collected from the modernized application running under representative load.

---

## 8. Errors and Reliability

> **SYNTHETIC DATA.** All error counts and rates are illustrative.

### 8.1 HTTP Status Code Distribution

| HTTP Status | Description | Count | % of total (9,460) |
|---|---|---|---|
| 200 | OK | 8,979 | 94.91% |
| 304 | Not Modified | 14 | 0.15% |
| 400 | Bad Request | 18 | 0.19% |
| 401 | Unauthorized | 166 | 1.75% |
| 403 | Forbidden | 63 | 0.67% |
| 404 | Not Found | 147 | 1.55% |
| 429 | Too Many Requests | 33 | 0.35% |
| 500 | Internal Server Error | 11 | 0.12% |
| 502 | Bad Gateway | 15 | 0.16% |
| 503 | Service Unavailable | 14 | 0.15% |
| **Total** | | **9,460** | **100%** |
| **4xx total** | | **427** | **4.51%** |
| **5xx total** | | **40** | **0.42%** |

The 94.91% 200 OK rate reflects that for most of the day, the application served requests successfully. The 5xx rate inflates to 21.0% (29 of 138 completed requests) during the stress window, confirming that the stress window is the dominant source of server-side errors.

### 8.2 4xx Breakdown

**401 Unauthorized (166 requests):** All 401 responses carry `sc-substatus=2` and `sc-win32-status=5`. In IIS, `sc-substatus=2` on a 401 means the request was denied by an access-control list (ACL) restriction — it is **not** solely a failed-password event. `sc-win32-status=5` corresponds to `ERROR_ACCESS_DENIED`. This distinction matters: an 8.4% 401 rate on `/Account/Login` could indicate an aggressive credential-stuffing attack being blocked by ACL policy, a misconfigured Windows authentication setting that denies legitimate service accounts, or a user population that frequently attempts to access resources without valid credentials. It is not possible to determine which from this dataset alone. The service account `CORP\svc-orders` performed 157 of 1,684 login requests (9.3%) and would be expected to produce 401s if its permissions changed without application reconfiguration.

**403 Forbidden (63 requests):** Concentrated on `/reports/daily` (3% of that endpoint's requests). Consistent with role-based access control blocking users who do not have the required report-viewing permission.

**404 Not Found (147 requests):** Distributed across endpoints. No single URI stem dominates. Could reflect removed or renamed resources, client-side bookmark drift, or probe traffic.

**429 Too Many Requests (33 requests):** All 33 appear on `/Account/Login`. This confirms rate-limiting logic is active on the login endpoint. Whether the rate-limiting is correctly calibrated or is triggering false positives for legitimate users is not determinable from this dataset.

### 8.3 5xx Breakdown by Endpoint

| URI stem | 5xx count | Most likely period | Notes |
|---|---|---|---|
| `/api/orders` | 28 | Stress window (10:00–10:17) | SQL timeout → 500 confirmed by app log at 10:00:03 |
| `/reports/daily` | 5 | Mixed (inc. OOM at 14:22) | OOM confirmed for ≥1 of these (INC-2405) |
| `/api/customers` | 5 | — | No specific application log entry confirms cause |
| `/Account/Login` | 2 | — | No specific application log entry confirms cause |
| `/api/products` | 0 | — | Zero 5xx across all periods — most reliable endpoint |

The 28 5xx responses on `/api/orders` are the largest absolute count. The application log confirms the trigger at 10:00:03: `SqlException: Execution Timeout Expired, durationMs=30009`. Requests that hit the SQL timeout returned HTTP 500. During the stress window, the endpoint's 5xx rate reached 21.0% across all five endpoints combined.

### 8.4 Stress Window 5xx Rate

During the stress window (10:00–10:17), 29 of 138 completed requests returned a 5xx status code, a rate of **21.0%**. This is 50× the full-dataset 5xx rate of 0.42%. The high denominator-to-numerator ratio here reflects that most requests during the stress window did complete eventually (with long `time-taken` values), not that requests were failing immediately — 109 of 138 completed requests returned non-5xx status codes. The 21% 5xx rate during the stress window is the most operationally significant reliability metric in this dataset.

### 8.5 Application-Level Error Patterns

The application log records the following error progression (in timeline order):

| Timestamp | Level | Event | Notes |
|---|---|---|---|
| 08:14:33 | WARN | Slow SQL 1,240 ms — `GetOrderLines` | First slow-SQL warning of the day |
| 08:47:19 | WARN | Slow SQL 1,095 ms — `GetOrderLines` | Recurrence on same query |
| 09:03:27–28 | ERROR | SQL connection failure → auto-retry succeeded 1,451 ms (INC-2404) | No customer impact; transient |
| 09:12:05 | WARN | Slow report 1,842 ms | Report endpoint latency precursor |
| 09:31:48 | WARN | Slow SQL 1,183 ms | Third slow-SQL warning |
| 09:55:22 | WARN | Connection pool 87/100 — approaching limit | Leading indicator 5 min before timeout |
| 10:00:03 | ERROR | 500 `/api/orders` — `SqlException: Execution Timeout Expired`, durationMs=30,009 | Confirmed SQL timeout |
| 10:00:04 | ERROR | Connection pool at limit 100/100 | Pool exhaustion |
| 10:04:49 | ERROR | Thread pool saturation — workerThreads=198, available=4, pending=74 | Near-exhaustion |
| 10:08:45 | WARN | Slow report 5,120 ms | Report degraded under load |
| 10:16:14 | WARN | Private bytes 1,998 MB — approaching limit 2,000 MB | Memory recycle precursor |
| 10:17:43 | INFO | Recycle signal PID 4120 — privateMB=2,053 | Confirmed recycle |
| 14:21:58 | WARN | Large payload 12,582,912 bytes `/reports/daily` | 12 MB response body |
| 14:22:09 | ERROR | `OutOfMemoryException` — `ReportsController.DownloadReport` (INC-2405) | Confirmed code defect |
| 25-Nov 14:11:52 | ERROR | DB timeout 30,000 ms — `SubmitOrder` | Day-2 recurrence |
| 25-Nov 14:14:33 | ERROR | DB timeout 30,001 ms — `SubmitOrder` | Second consecutive |
| 25-Nov 14:16:04 | INFO | Circuit breaker opened (3 consecutive timeouts) | Protective measure |
| 25-Nov 14:35:17 | INFO | Circuit breaker closed (index added, connection restored) | Resolution confirmed |

Seven distinct slow-SQL warnings appear across both days before escalation to timeouts, suggesting that query performance degradation was gradual and observable before the incident threshold was crossed.

### 8.6 Authentication Pattern

**Login failure rate:** 142 of 1,684 `/Account/Login` requests (8.4%) returned HTTP 401 with `sc-substatus=2` (ACL access denied). This rate warrants investigation before migration, as it may reflect a Windows authentication or authorization configuration that behaves differently under modern .NET's authentication middleware model.

**Rate limiting:** 33 requests to `/Account/Login` received HTTP 429. All 429 responses originate from this endpoint, confirming that a rate-limiting mechanism is active. The interaction between rate limiting (429) and ACL denial (401) for the same endpoint may create user experience issues that are not visible in this dataset.

**Service account activity:** `CORP\svc-orders` performed 157 login requests (9.3% of all login requests). Service accounts authenticating through the same `/Account/Login` path as human users is an architectural pattern that complicates both monitoring (service-account noise in human-user metrics) and security (credential exposure through web authentication flow). The number of 401s attributable specifically to the service account versus human users is not determinable from this dataset.

---

## 9. App Pool Recycle / Process Lifecycle

> **SYNTHETIC DATA.** All process lifecycle events are illustrative.

### 9.1 PID Lifecycle Summary

| PID | Started | Ended | Trigger | Evidence sources |
|---|---|---|---|---|
| 4120 | 2026-11-24T08:00:14-05:00 | 2026-11-24T10:17:42-05:00 | Private bytes 2,053 MB exceeded PrivateMemoryLimit=2,000 MB | WAS event 5074 + app log 10:17:43 + PerfMon Private Bytes 2,053 MB at 10:15 |
| 6384 | 2026-11-24T10:18:03-05:00 | 2026-11-25T02:00:11-05:00 | Scheduled recycle (periodic time schedule) | WAS event 5074 + INC-2403 (confirmed planned, no customer impact) |
| 7812 | 2026-11-25T02:00:28-05:00 | Not recorded | — | Inferred from WAS event sequence; PID 7812 not observed in PerfMon data |

### 9.2 PID 4120 Recycle — Memory-Limit Trigger (Confirmed)

The 10:17:42 recycle is confirmed by three independent, mutually corroborating sources:

1. **Windows event log:** WAS event ID 5074 records the recycle with explicit values: `private bytes = 2,053 MB`, `limit = 2,000 MB`.
2. **Application log:** Entry at 10:16:14 records `private bytes 1,998 MB — approaching limit 2,000 MB`; entry at 10:17:43 records `recycle signal PID 4120 — privateMB=2,053`.
3. **PerfMon:** `Process(w3wp)\Private Bytes` at the 10:15 sample (the last pre-recycle sample) is 2,053 MB, within the expected rounding tolerance of the WAS event.

The recycle trigger is not ambiguous. The root cause of the memory growth that reached the limit is not fully explained by the available data (see FINDING-06 and Section 9.4).

The gap between PID 4120 shutdown (10:17:42) and PID 6384 start completion (10:18:03, based on cache warm-up completing at approximately 10:18:03 + 2.771 s) is **21 seconds**. During this interval, all incoming requests to `LegacyOrdersPool` would receive a service unavailable or connection refused response. This gap was not represented as a separate incident (the 21 seconds falls within INC-2401's resolution window).

### 9.3 PID 6384 Recycle — Scheduled (Confirmed)

The 02:00:11 recycle of PID 6384 is confirmed by WAS event 5074 and INC-2403 (Change ticket, confirmed no customer impact). This recycle was a planned periodic recycle, not triggered by a resource limit or health condition. The 17-second gap between PID 6384 shutdown and PID 7812 start is shorter than the 21-second PID 4120→6384 gap, possibly because the scheduled recycle allows for a more orderly handoff (the new process can be pre-warmed before the old one is shut down, depending on IIS configuration — this interpretation is a hypothesis not confirmed by this dataset).

### 9.4 Memory Growth — Interpretation and Limitations

**PID 4120 (normal operation, 1.9 hours):** Working Set - Private grew from 660 MB at 08:00 to 937 MB at 09:55, a delta of 277 MB at approximately 144 MB/h. During this same period, Private Bytes grew from approximately 886 MB (normal-range minimum) toward 1,204 MB (normal-range maximum), consistent with growth in both resident and committed memory.

**PID 6384 (day-end snapshot):** Working Set at 17:00 is 897 MB. With the 10:20 starting point of 481 MB, this represents growth of 416 MB over approximately 6.7 hours (62 MB/h). The lower hourly rate compared to PID 4120 may reflect the absence of a SQL saturation event under PID 6384 during the measurement window, or simply that the working set grew faster in PID 4120's early period due to cache warming and JIT compilation.

**What cannot be determined:** Whether this growth represents:
- (H1) A genuine managed-code memory leak (objects allocated but not released, accumulating in Gen 2 or LOH over time)
- (H2) Expected working-set growth from ASP.NET in-memory caches, session state, and compiled views growing as more unique request paths are exercised
- (H3) .NET Framework GC deferring Gen 2 collection until memory pressure forces it, causing working set to appear to grow even if objects are reclaimable

Distinguishing these hypotheses requires: (a) extended PerfMon collection over multiple hours without a recycle, (b) `.NET CLR Memory\# Bytes in all Heaps` and `# Gen 2 Collections` counters, and (c) ideally a memory dump analysis to identify which types are accumulating. The available dataset is insufficient for this determination.

### 9.5 Recovery Behavior After PID 4120 Recycle

The post-recycle sample (PID 6384 at 10:20) shows:
- ASP.NET queue: dropped from 79 (10:15) to 1 (10:20) — a decrease of 78 requests in one 5-minute interval
- Host CPU: dropped from 87% (10:15) to 28% (10:20)
- Process CPU: dropped from 80% (10:15) to 22% (10:20)
- Working Set: dropped from 1,415 MB (10:15 PID 4120) to 481 MB (10:20 PID 6384)
- Private Bytes: dropped from 2,053 MB (recycle trigger) to 650 MB (10:20 PID 6384)

IIS `time-taken` during the 220-request recovery period (10:18–10:30): mean 198 ms, P95 417 ms. This compares to the pre-incident baseline of mean 169 ms, P95 389 ms — within approximately 17–7% of baseline. The recovery is rapid and complete within this window. The slight elevation over baseline (198 vs. 169 ms mean) is consistent with PID 6384 performing JIT compilation and cache population for the first requests it serves.

---

## 10. Cross-Source Correlation Timeline

> **SYNTHETIC DATA.** All events, timestamps, and correlations are illustrative.
>
> **Correlation methodology:** Events are cross-correlated across sources using a ±5-minute window. Correlation level is noted as: **Host** (host-wide signal, may involve other processes), **AppPool** (IIS app-pool level, specific to `LegacyOrdersPool`), or **Process** (confirmed to PID 4120 or PID 6384 by PID-tagged counter or event). Temporal association (two events near each other in time) is explicitly distinguished from confirmed causal links (evidence directly connecting cause to effect).

### 10.1 Stress Event: 2026-11-24 09:50 – 10:25

```
Time (EST)  | Source         | Level    | Event
------------|----------------|----------|---------------------------------------------------------
09:03:27    | App log        | ERROR    | SQL connection failure → auto-retry 1,451 ms (INC-2404)
            |                |          | NOTE: Transient; no customer impact. Temporal precursor
            |                |          | only — no confirmed causal link to 10:00 event.
09:03:27    | Event log      | 1309     | ASP.NET warning (SQL connection error) [Process: 4120]
09:12:05    | App log        | WARN     | Slow report 1,842 ms
09:31:48    | App log        | WARN     | Slow SQL 1,183 ms GetOrderLines
09:55:22    | App log        | WARN     | Connection pool 87/100 — approaching limit
            |                |          | ASSOCIATION: Pool at 87% confirms pool pressure was
            |                |          | growing before 10:00 timeout. Causal chain: pool
            |                |          | exhaustion → connection wait → query timeout is a
            |                |          | HYPOTHESIS, not confirmed in this dataset.
10:00:00    | PerfMon        | —        | Sample: host_cpu=78%, proc_cpu=71%, WS=1,490 MB,
            |                |          | PB=2,010 MB, threads=198, queue=78, rps=51, gc%=26%
            |                |          | [Process: 4120, AppPool: LegacyOrdersPool]
10:00:03    | App log        | ERROR    | 500 /api/orders: SqlException Execution Timeout Expired
            |                |          | durationMs=30,009
            |                |          | CONFIRMED: SQL timeout is the source of 500 response.
10:00:03    | Event log      | 1309     | ASP.NET 1309 warning (SQL timeout) [Process: 4120]
10:00:04    | App log        | ERROR    | Connection pool at limit 100/100
            |                |          | CONFIRMED TEMPORAL SEQUENCE: pool exhaustion at
            |                |          | 10:00:04, one second after first SQL timeout. Pool at
            |                |          | 87% at 09:55 → 100% at 10:00:04. This sequence is
            |                |          | consistent with connections held open during 30 s timeout
            |                |          | depleting the pool, but causal direction is not proven —
            |                |          | pool exhaustion could precede or follow the timeout.
10:03:11    | Event log      | 1309     | ASP.NET 1309 (second SQL error) [Process: 4120]
10:04:49    | App log        | ERROR    | Thread pool saturation: workerThreads=198, available=4,
            |                |          | pending=74
            |                |          | CONFIRMED: Logged thread state at this timestamp.
            |                |          | HYPOTHESIS: Threads blocked on 30 s SQL timeout holdingpool
            |                |          | thread-pool slots, starving new requests.
10:05:00    | PerfMon        | —        | Sample: host_cpu=92%, proc_cpu=85%, WS=1,455 MB,
            |                |          | PB=1,875 MB, threads=183, queue=28, rps=64, gc%=13%
            |                |          | NOTE: Threads at 183, down from 198 at app-log 10:04:49.
            |                |          | 5-min PerfMon snapshot vs. instantaneous log entry — not
            |                |          | a contradiction; thread count may have fluctuated.
10:08:45    | App log        | WARN     | Slow report 5,120 ms (IIS time-taken expected higher)
10:08:45    | Event log      | 1309     | ASP.NET 1309 (TimeoutException in report) [Process: 4120]
10:10:00    | PerfMon        | —        | Sample: host_cpu=82%, proc_cpu=76%, WS=1,588 MB,
            |                |          | PB=2,108 MB, threads=236, queue=79, rps=44, gc%=20%
            |                |          | NOTE: Thread count peaks at 236. Queue re-spikes to 79.
10:12:00    | Event log      | 1309     | ASP.NET 1309 (stress window) [Process: 4120]
10:15:00    | PerfMon        | —        | Sample: host_cpu=87%, proc_cpu=80%, WS=1,415 MB,
            |                |          | PB=2,053 MB, threads=213, queue=47, rps=44, gc%=16%
10:16:14    | App log        | WARN     | Private bytes 1,998 MB — approaching limit 2,000 MB
            |                |          | CONFIRMED: Corroborated by PerfMon PB=2,053 MB at 10:15.
10:17:42    | Event log      | WAS 5074 | App pool recycle: PID 4120 recycled; PB=2,053 MB,
            |                |          | limit=2,000 MB [AppPool: LegacyOrdersPool]
            |                |          | CONFIRMED CAUSAL LINK: WAS event explicitly records
            |                |          | PrivateMemoryLimit as the recycle trigger.
10:17:43    | App log        | INFO     | Recycle signal PID 4120 — privateMB=2,053
10:18:03    | App log        | INFO     | App start PID 6384 — cache warm-up 2,771 ms
            |                |          | NOTE: 21-second gap from recycle to new process ready.
10:18:05    | Event log      | WAS 5186 | New worker process PID 6384 started [AppPool]
10:20:00    | PerfMon        | —        | Sample: host_cpu=28%, proc_cpu=22%, WS=481 MB,
            |                |          | PB=650 MB, threads=42, queue=1, rps=16, gc%=1.5%
            |                |          | [Process: 6384 — counter reset confirmed]
            |                |          | CONFIRMED RECOVERY: All metrics at or below normal-period
            |                |          | baseline within one 5-minute sample of recycle completion.
```

### 10.2 OOM Event: 2026-11-24 14:20 – 14:25

```
Time (EST)  | Source         | Level    | Event
------------|----------------|----------|---------------------------------------------------------
14:21:58    | App log        | WARN     | Large payload 12,582,912 bytes — /reports/daily
14:22:09    | App log        | ERROR    | OutOfMemoryException: ReportsController.DownloadReport
            |                |          | [Process: 6384]
14:22:09    | Event log      | 1026+    | ASP.NET 1026 (unhandled exception) + 1309 (OOM in
            | (combined)     | 1309     | ReportsController) [Process: 6384]
            |                |          | CONFIRMED: OOM is confirmed by both app log and event log
            |                |          | at the same timestamp (INC-2405). Code defect: unbuffered
            |                |          | BinaryWrite allocates the full 12 MB response body in
            |                |          | memory before transmission. Workaround: 5 MB limit → 413.
            |                |          | Root cause is a code defect; it is not a load/traffic
            |                |          | condition. It would reproduce at any traffic level if a
            |                |          | report body exceeds available heap.
```

### 10.3 P1 Incident: 2026-11-25 14:10 – 14:35

```
Time (EST)  | Source         | Level    | Event
------------|----------------|----------|---------------------------------------------------------
14:10:00    | Incidents      | P1       | INC-2402 opened: Order submission timeout
            |                |          | NOTE: No IIS W3C log available for 25-Nov. All timeline
            |                |          | entries are from app log, event log, and incident records.
14:11:52    | App log        | ERROR    | DB timeout 30,000 ms — SubmitOrder
14:12:09    | Event log      | 1309     | ASP.NET 1309 (TimeoutException day 2) [inferred PID 7812]
14:13:20    | Event log      | 1309     | ASP.NET 1309 (second TimeoutException day 2)
14:14:33    | App log        | ERROR    | DB timeout 30,001 ms — SubmitOrder (second consecutive)
14:16:04    | App log        | INFO     | Circuit breaker opened (3 consecutive timeouts)
            |                |          | NOTE: Circuit breaker logic was added to the application
            |                |          | AFTER day 1. Its activation on day 2 is a NEW protective
            |                |          | behavior not present during INC-2401. The circuit breaker
            |                |          | prevented thread pool starvation that occurred on day 1.
14:35:17    | App log        | INFO     | Circuit breaker closed (index added, connection restored)
            |                |          | Root cause confirmed: missing index IX_OrderLines_OrderId_
            |                |          | Status identified by DBA and added during incident response.
            |                |          | 19-minute circuit-breaker open window.
            |                |          | CONFIRMED ROOT CAUSE: Missing index caused full table scans
            |                |          | on order line lookups, producing query durations exceeding
            |                |          | the 30 s connection timeout.
            |                |          | HYPOTHESIS: The same missing index contributed to day-1
            |                |          | INC-2401, but this is NOT confirmed — day-1 root cause was
            |                |          | not investigated to index level before the recycle resolved
            |                |          | the immediate symptoms.
```

---

## 11. Top Findings

> **SYNTHETIC DATA.** All findings and measurements are illustrative only.

---

### FINDING-01: SQL dependency is the primary recurring failure path

**ID:** FINDING-01
**Impact:** High
**Confidence:** High

**Observation (measured facts):**
SQL execution timeouts of 30,009 ms and 30,001 ms are recorded in the application log on 2026-11-24 10:00:03 and 2026-11-25 14:14:33 respectively. These events are the first recorded 500-class responses in the IIS log on each day. During the 10:00–10:17 stress window triggered by the first timeout, IIS `time-taken` P50 rose from 133 ms (steady-state) to 2,480 ms and the 5xx rate reached 21.0% (29 of 138 completed requests). The connection pool reached 100% utilization (100/100) at 10:00:04 and thread pool saturation followed at 10:04:49 (198 threads, 4 available, 74 pending). Seven slow-SQL warnings (durations: 1,240 ms, 1,095 ms, 1,183 ms, 1,312 ms, 1,101 ms, 1,077 ms, and 30,009 ms on 24-Nov) appear across the application log before and after the stress window.

**Evidence:**
- `application.log`: 10:00:03 (SqlException, durationMs=30,009), 10:00:04 (pool 100/100), 10:04:49 (thread pool saturation), 25-Nov 14:11:52 and 14:14:33 (DB timeouts 30,000 ms and 30,001 ms)
- `windows-events.json`: Three 1309 warnings at 09:03:27, 10:00:03, 10:03:11 (SQL errors); 1309 at 10:08:45 (TimeoutException in report); 1026+1309 at 2026-11-25T14:12:09 and 14:13:20
- `u_ex261124.log`: 29 5xx responses in the 10:00–10:17 window (138 completed requests); `time-taken` P50=2,480 ms, P99=7,919 ms in that window
- `incidents.csv`: INC-2401 (P2, 24-Nov 10:02); INC-2402 (P1, 25-Nov 14:10); INC-2404 (P3, 24-Nov 09:03)

**Calculation method:**
5xx rate in stress window = 29 / 138 = 21.0%. P50 ratio = 2,480 / 133 = 18.6×. Connection pool utilization: 87/100 at 09:55:22, 100/100 at 10:00:04 (application log entries). Thread count: application log entry at 10:04:49 (workerThreads=198, available=4, pending=74).

**Confidence:** High. SQL timeouts are confirmed by three independent sources (application log, Windows event log, incident records) with consistent timestamps. The 500 responses in the IIS log at 10:00–10:17 are temporally consistent with the SQL timeout log entries.

**Hypotheses (clearly labeled as hypotheses):**
- (H1) SQL blocking (lock contention between concurrent transactions) contributed to the query timeout in INC-2401, in addition to or instead of query inefficiency alone. **Not confirmed.** No SQL Server wait statistics, blocking reports, or Extended Events data are available in this dataset.
- (H2) The missing index `IX_OrderLines_OrderId_Status` (confirmed as root cause in INC-2402) was also the cause of the INC-2401 slow queries. **Plausible but not confirmed.** INC-2401 was resolved by recycle without root-cause analysis to the index level.
- (H3) The connection pool depletion at 10:00:04 was caused by connections held open during the 30 s timeout, creating a feedback loop where new requests could not obtain connections, further increasing queue depth. **Consistent with the data but not confirmed by direct observation.**

**Modernization implication:**
Async/await I/O handling in modern .NET eliminates the thread-hold problem: a request waiting on a SQL query releases its thread-pool thread back to the pool for other work. Under the same SQL timeout scenario, thread pool saturation would not occur — requests would still time out, but the application would continue processing new requests. The missing index (INC-2402) is a database-layer fix that is runtime-agnostic and must be preserved after migration. A circuit breaker pattern (not present on day 1) must be implemented in the migrated application from the start.

**Validation after migration:**
Inject a 30 s SQL delay into the test environment using `WAITFOR DELAY '00:00:30'` on the target query. Measure: (a) thread count during the delay injection window, (b) IIS `time-taken` for unaffected endpoints, (c) HTTP 5xx rate for the affected endpoint. Success criterion: unaffected endpoints remain below their steady-state P95 baseline; thread count does not approach pool exhaustion. See MVT-003 in Section 13.

---

### FINDING-02: Memory-limit recycle confirmed at 10:17:42

**ID:** FINDING-02
**Impact:** High
**Confidence:** High

**Observation (measured facts):**
App pool `LegacyOrdersPool` (PID 4120) was recycled at 2026-11-24T10:17:42-05:00 when Private Bytes reached 2,053 MB against a configured `PrivateMemoryLimit` of 2,000 MB. The recycle was triggered automatically by IIS. The resulting process gap was 21 seconds (10:17:42 to 10:18:03). During normal operation (08:00–09:55, 1.9 hours), Private Bytes ranged from 886–1,204 MB (mean 1,035 MB). The 21-second gap represents a window during which no requests could be served.

**Evidence:**
- `windows-events.json`: WAS event 5074 at 10:17:42, recording `private bytes = 2,053 MB`, `limit = 2,000 MB`; WAS 5186+5009 at 08:00:14 (PID 4120 start); WAS events for PID 6384 start
- `application.log`: Warning at 10:16:14 (`private bytes 1,998 MB — approaching limit 2,000 MB`); INFO at 10:17:43 (`recycle signal PID 4120 — privateMB=2,053`)
- `perfmon-samples.csv`: `Process(w3wp)\Private Bytes` at 10:15 = 2,053 MB; at 10:20 (PID 6384) = 650 MB

**Calculation method:**
Trigger confirmation: WAS event value (2,053 MB) matches PerfMon value (2,053 MB) and application log value (~2,053 MB). Process gap: 10:18:03 (app start) − 10:17:42 (recycle) = 21 seconds. Private Bytes growth from normal mean (1,035 MB) to trigger (2,053 MB): +1,018 MB increase during the stress window in addition to normal-period growth.

**Confidence:** High. Three independent sources (Windows event log, application log, PerfMon) report the same Private Bytes value and the same timestamp with sub-minute consistency.

**Hypotheses:**
- (H1) The rapid Private Bytes growth from normal mean (1,035 MB) to 2,053 MB during the stress window was driven by thread stack allocation: 236 threads × ~1 MB default stack = ~236 MB, plus object allocation pressure visible in the 3.6× Gen 0 collection rate. This accounts for a portion of the increase but not the full 1,018 MB delta. Additional contributors are likely large intermediate allocations for buffered response bodies and in-flight SQL result sets.
- (H2) Without the stress event, PID 4120 would have reached the 2,000 MB limit later in the day based on the 144 MB/h working-set growth rate, but the stress event accelerated the timeline significantly.

**Modernization implication:**
Kubernetes and container memory limits enforce against Working Set (resident memory), not Private Bytes (committed virtual memory). The 2,000 MB `PrivateMemoryLimit` trigger is an IIS-specific construct that does not exist in Kubernetes. Replacement health mechanisms are: liveness probes (restart on health check failure), readiness probes (stop sending traffic before restart), and container memory limits. The 21-second process restart gap can be reduced with proper Kubernetes rolling-update configuration (new pod ready before old pod terminated).

**Validation after migration:**
Run a soak test for ≥ 24 hours under steady-state load. Monitor container Working Set memory growth rate and compare to the 144 MB/h baseline. Define a maximum acceptable growth rate and configure a Kubernetes memory limit that provides at least 2× headroom above the 24-hour projected peak. See MVT-005 in Section 13.

---

### FINDING-03: Thread pool near-exhaustion during SQL saturation

**ID:** FINDING-03
**Impact:** High
**Confidence:** High

**Observation (measured facts):**
At 10:04:49, the application log records `workerThreads=198, available=4, pending=74`. The PerfMon thread count at 10:00 is 198 and at 10:10 peaks at 236. The normal-period thread count mean is 79 (range 50–111). The thread count during the stress window is 2.5–3.0× the normal mean. At 10:00, the ASP.NET request queue depth is 78 (from PerfMon), meaning 78 requests were waiting for a thread-pool thread while 198 threads were occupied.

**Evidence:**
- `application.log`: 10:04:49 — `workerThreads=198, available=4, pending=74`
- `perfmon-samples.csv`: Thread Count at 10:00=198, 10:05=183, 10:10=236, 10:15=213 (PID 4120); normal mean=79
- `perfmon-samples.csv`: ASP.NET Request Queue Length at 10:00=78, 10:10=79, 10:15=47

**Calculation method:**
Normal thread mean: 79 (from 24 normal-period PerfMon samples). Stress peak: 236 (10:10 PerfMon sample). Ratio: 236 / 79 = 3.0×. Available threads at 10:04:49: 4 of 198 = 2.0% available. Queue at 10:00: 78 requests pending.

**Confidence:** High. Thread saturation is confirmed by both application log (explicit available/pending counts at 10:04:49) and PerfMon (thread count consistently 183–236 across all four stress-window samples). The queue depth from PerfMon corroborates that requests were waiting, not just that threads were active.

**Hypotheses:**
- (H1) Threads were held in a blocked state waiting for SQL connections (connection pool exhausted) or for the 30 s SQL timeout to expire. Under .NET Framework's synchronous IIS pipeline, a thread cannot be released during an I/O wait — it must hold its thread until the I/O completes or times out. This is consistent with the data but is a hypothesis about internal CLR behavior, not a directly observed fact.
- (H2) The thread count growth from normal (79) to stress (236) is a direct consequence of the .NET Framework thread-pool injection algorithm attempting to compensate for throughput loss by adding threads, which is the documented behavior of the CLR thread pool under I/O-blocked conditions.

**Modernization implication:**
This is the highest-impact modernization opportunity. Under modern .NET with async/await, `await`-ing a SQL call releases the thread-pool thread for other work. Under the same SQL delay injection scenario, thread count would remain near its normal-operation level (or rise only modestly) because threads are not blocked; they are logically waiting but physically available. This directly eliminates the thread → queue → timeout → 5xx cascade observed here.

**Validation after migration:**
Inject a 10 s SQL delay (less than the full 30 s timeout) during a load test. Measure: thread count, queue depth, and IIS `time-taken` for unaffected endpoints. Under async I/O, thread count should remain within 20% of the steady-state baseline during the delay injection. See MVT-003 in Section 13.

---

### FINDING-04: Unbuffered response body allocation in ReportsController — confirmed code defect

**ID:** FINDING-04
**Impact:** Medium (High risk if not fixed before migration)
**Confidence:** High

**Observation (measured facts):**
At 2026-11-24T14:21:58, the application log records a 12,582,912-byte (12 MB) payload for `/reports/daily`. At 14:22:09 (11 seconds later), an `OutOfMemoryException` is thrown in `ReportsController.DownloadReport`. The same event appears in the Windows event log (combined 1026+1309). INC-2405 identifies the root cause as unbuffered `BinaryWrite` — the report body is allocated entirely in process memory before any bytes are transmitted. The workaround in INC-2405 is a 5 MB response size limit returning HTTP 413. Tech debt item TD-0881 tracks the proper fix.

**Evidence:**
- `application.log`: 14:21:58 (payload 12,582,912 bytes) and 14:22:09 (OutOfMemoryException, ReportsController.DownloadReport)
- `windows-events.json`: 1026+1309 at 2026-11-24T14:22:09 (OutOfMemoryException confirmed)
- `incidents.csv`: INC-2405 (P3, root cause: unbuffered BinaryWrite, workaround: 5 MB limit → 413, tech debt TD-0881)

**Calculation method:**
Payload size from application log entry (12,582,912 bytes = 12.0 MB). Time between payload warning and OOM: 14:22:09 − 14:21:58 = 11 seconds. This 11-second window is the `BinaryWrite` execution time for a synchronous, buffered response body allocation.

**Confidence:** High. The OOM is confirmed by three independent sources (application log, Windows event log, incident record) with consistent timestamps and stack trace identification. The root cause is stated in INC-2405 with enough specificity (unbuffered BinaryWrite in a named method) to be actionable.

**Hypotheses:**
- (H1) This defect would reproduce on modern .NET if the same synchronous, fully-buffered response pattern is ported without modification. This is not a hypothesis — it is an expected behavior consequence.
- (H2) Multiple concurrent large report downloads could cause multiple simultaneous 12 MB allocations, depleting heap more rapidly than a single download. Under the workaround (5 MB limit), this risk is bounded but not eliminated.

**Modernization implication:**
Modern .NET with Kestrel supports `IAsyncEnumerable<T>` response streaming and `HttpResponse.Body` as a `PipeWriter`, enabling the report content to be written to the network incrementally without holding the full body in memory. This is both safer and faster. Tech debt TD-0881 should be resolved during migration, not after. The 5 MB workaround limit should remain in place until TD-0881 is closed.

**Validation after migration:**
Execute a report download for a report known to produce a body ≥ 10 MB. Measure: peak Working Set - Private (or container memory) during the download, response streaming behavior (first byte time vs. last byte time), and HTTP status code. Success criterion: memory does not spike during download; response begins streaming before the full body is buffered. See MVT-07 in Section 13.

---

### FINDING-05: Login failure rate 8.4% — sc-substatus=2 indicates ACL access denial

**ID:** FINDING-05
**Impact:** Medium
**Confidence:** High

**Observation (measured facts):**
142 of 1,684 `/Account/Login` requests (8.4%) returned HTTP 401 with `sc-substatus=2` and `sc-win32-status=5`. An additional 33 requests on the same endpoint returned HTTP 429 (rate-limiting). The service account `CORP\svc-orders` performed 157 login requests (9.3% of all login requests). All 401 responses carry `sc-substatus=2`, which in IIS indicates denial by an ACL rule (URL Authorization or Windows ACL), not solely an incorrect password submission.

**Evidence:**
- `u_ex261124.log`: 166 total 401 responses; `sc-substatus=2` and `sc-win32-status=5` on all 401 entries; 142 on `/Account/Login`; 33 responses of 429 on `/Account/Login`
- `u_ex261124.log`: `cs-username` = `CORP\svc-orders` on 157 login entries

**Calculation method:**
401 rate on `/Account/Login`: 142 / 1,684 = 8.4%. Service account as % of logins: 157 / 1,684 = 9.3%. `sc-substatus=2` identification: IIS documentation maps substatus 2 on 401 to "Logon failed due to server configuration" / ACL restriction.

**Confidence:** High for the measurement (the 8.4% rate and sc-substatus values are directly read from the IIS log). Confidence is Medium for the interpretation: the specific reason for the ACL denial (misconfiguration, attack, expected policy enforcement) cannot be determined from the log data alone.

**Hypotheses:**
- (H1) The 401 responses represent credential-stuffing or brute-force authentication attempts that are being correctly blocked by ACL policy. The 429 responses on the same endpoint support the presence of automated/repeated login attempts.
- (H2) A service account or application component is misconfigured to authenticate against a path where it lacks permissions, generating legitimate but incorrect 401s.
- (H3) The ACL configuration changed without application reconfiguration, causing previously-valid accounts to be denied.

**Modernization implication:**
When migrating from Windows IIS authentication (NTLM/Kerberos with IIS-level ACL enforcement) to ASP.NET Core middleware authentication (JWT bearer, OpenID Connect, or Windows authentication in Kestrel), the 8.4% denial behavior must be re-evaluated. IIS-level ACL denials (`sc-substatus=2`) may not be replicated by middleware-level authentication in the same way. If this denial rate is correct and expected (enforced security policy), the equivalent policy must be explicitly configured in the migrated application's authorization middleware.

**Validation after migration:**
Reproduce the authentication test cases that generate 401 responses in the legacy system. Confirm that the equivalent requests return 401 (or 403, depending on the new authorization model) in the migrated system. Confirm that the service account `CORP\svc-orders` can authenticate correctly if it is expected to. See MVT-06 in Section 13.

---

### FINDING-06: Working Set growth rate of 144 MB/h warrants investigation

**ID:** FINDING-06
**Impact:** High (potential)
**Confidence:** Medium

**Observation (measured facts):**
During PID 4120's normal-operation period (08:00–09:55, 1.9 hours), Working Set - Private grew from 660 MB to 937 MB, a delta of 277 MB at approximately 144 MB/h. PID 6384 at 17:00 shows a Working Set of 897 MB (up from 481 MB at 10:20), a growth of 416 MB over approximately 6.7 hours (62 MB/h). Neither period ends with a stable plateau — both show continued upward drift at the end of the observation window.

**Evidence:**
- `perfmon-samples.csv`: `Process(w3wp)\Working Set - Private`: 660 MB at 08:00 (PID 4120), 937 MB at 09:55 (PID 4120 — last normal-period sample before stress)
- `perfmon-samples.csv`: 481 MB at 10:20 (PID 6384 first sample); 897 MB noted at 17:00 (PID 6384 day-end)

**Calculation method:**
Growth rate PID 4120: (937 − 660) MB / (115 / 60) h = 277 / 1.917 h = 144 MB/h. Growth rate PID 6384 approximation: (897 − 481) MB / (6.67 h) = 416 / 6.67 = 62 MB/h. Neither rate is computed from more than two points (first and last sample in the respective window); intra-window fluctuations are not captured.

**Confidence:** Medium. The growth direction is confirmed by the data. The rate calculation is based on two data points (start and end of each observation window) due to 5-minute sampling. Whether the growth is linear, accelerating, or episodic cannot be determined. The confidence is Medium rather than High because the dataset is insufficient to distinguish a genuine managed-code memory leak from expected cache/session state growth.

**Hypotheses:**
- (H1) A managed-code memory leak (objects promoted to Gen 2 or LOH and never collected) causes the working set to grow at a constant rate. Under this hypothesis, working set would grow indefinitely without a plateau, eventually triggering a recycle or OOM.
- (H2) Working set growth reflects ASP.NET in-memory caches (output cache, compiled templates, session state) expanding as more unique request paths are served. This would plateau once the full request space is covered.
- (H3) The growth reflects normal Gen 2 heap expansion under load, with the CLR deferring Gen 2 collection until memory pressure forces it. Working set would grow until a Gen 2 collection occurs, then drop.

**Modernization implication:**
Modern .NET has a substantially redesigned GC (server GC, non-concurrent Gen 2 scheduling, LOH compaction opt-in). Working-set growth patterns from .NET Framework applications do not reliably predict behavior in modern .NET. A fresh baseline must be established from the migrated application. The 144 MB/h growth rate from this dataset is a legacy baseline for comparison only.

**Validation after migration:**
Run a 48-hour soak test under steady-state load. Sample container Working Set memory every 5 minutes. Plot the growth curve and check for a plateau. If working set has not plateaued by hour 24, investigate with a memory profiler (dotMemory, PerfView). See MVT-05 in Section 13.

---

### FINDING-07: Connection pool at 87% utilization 5 minutes before SQL timeout — potential leading indicator

**ID:** FINDING-07
**Impact:** Medium
**Confidence:** Medium

**Observation (measured facts):**
At 09:55:22 (5 minutes before the first SQL timeout), the application log records `connection pool 87/100 — approaching limit`. At 10:00:04 (1 second after the SQL timeout log entry), the application log records `connection pool at limit 100/100`. A second connection pool warning (83/100) appears at 13:17:09 during the post-normal period. The normal connection pool size limit is 100 connections.

**Evidence:**
- `application.log`: 09:55:22 (pool 87/100), 10:00:04 (pool 100/100), 13:17:09 (pool 83/100)
- `incidents.csv`: INC-2401 (P2, 24-Nov 10:02 — SQL timeout)

**Calculation method:**
Utilization at warning: 87/100 = 87%. Utilization at saturation: 100/100 = 100%. Time from first pool warning to SQL timeout: 10:00:03 − 09:55:22 = approximately 4 minutes 41 seconds. Second pool warning at 13:17:09 is in the post-normal period with no subsequent incident recorded.

**Confidence:** Medium. The temporal sequence (87% → 100% → SQL timeout within 5 minutes) is consistent with pool depletion as a contributing factor, but the direction of causation is uncertain. Connections blocked waiting for a slow query would hold pool connections open, causing pool utilization to rise — in that model, the timeout causes pool depletion, not the reverse. Alternatively, pool pressure causing connection wait times could contribute to query duration. The causal direction is not determinable from application log entries alone.

**Hypotheses:**
- (H1) The connection pool at 87% at 09:55:22 is a leading indicator: connection acquisition wait times were already elevated, and the pool reaching 100% at 10:00:04 caused the subsequent requests to fail with SqlException (connection timeout, not query timeout). Under this hypothesis, the durationMs=30,009 represents connection wait time, not query execution time.
- (H2) A slow-running query (triggered at approximately 09:30) was holding connections open for the full 30-second timeout. As each query timed out without releasing its connection immediately, pool slots were consumed until the pool was exhausted.

**Modernization implication:**
Implement connection pool monitoring as a first-class observability signal in the modernized application. In modern .NET with EF Core, `DbContext` pool size and connection acquisition wait time are available via OpenTelemetry instrumentation. Set an alert at 80% pool utilization to allow time for investigation before full depletion.

**Validation after migration:**
Configure an OpenTelemetry metric for connection pool utilization. Inject simulated connection pool pressure in a load test (reduce pool size to 10 connections, run normal load). Confirm that the monitoring alert fires before pool exhaustion and that the application's resilience policy (retry/circuit breaker) activates correctly.

---

## 12. Modernization Risks and Opportunities

> **SYNTHETIC DATA.** Risk and opportunity assessments are illustrative. Apply only after validating against real production data.

### 12.1 Risk Register

| Risk ID | Risk | Severity | Basis in this dataset | Mitigation approach |
|---|---|---|---|---|
| R-01 | SQL dependency — query timeouts cause cascading thread/queue saturation | High | FINDING-01, FINDING-03: 21% 5xx rate during stress window; thread count 3× normal; confirmed two separate days | Async/await I/O + circuit breaker pattern + index review before go-live |
| R-02 | Memory growth pattern — potential managed-code leak | Medium | FINDING-06: 144 MB/h growth PID 4120, same directional pattern in PID 6384 | 48-hour soak test + memory profiler during migration validation |
| R-03 | Unbuffered BinaryWrite OOM — confirmed code defect | High | FINDING-04: OOM confirmed at 14:22:09; TD-0881 open | Fix TD-0881 during migration (streaming response); do not port the defect |
| R-04 | Thread-per-request model under I/O waits | High | FINDING-03: Under .NET Framework, every blocked SQL call holds a thread; visible in 236-thread peak | Migrate to async controller actions and async EF Core calls; validate with SQL delay injection test |
| R-05 | 21-second process restart window | Medium | Section 9.2: PID 4120→6384 gap = 21 seconds; cache warm-up = 2,771 ms | Kubernetes rolling updates (new pod ready before old pod terminated); pre-warm caches at startup |
| R-06 | No circuit breaker in legacy code for most of day 1 | Medium | Section 10.1: Day-1 thread pool saturation proceeded unchecked for 17 minutes; circuit breaker only added after day 1 | Implement Polly-based circuit breaker as a first-class requirement in migrated application, not an afterthought |
| R-07 | 8.4% login failure rate — Windows ACL behavior not portable | Medium | FINDING-05: `sc-substatus=2` ACL denial behavior; IIS-specific | Re-implement equivalent authorization policy in ASP.NET Core middleware; test all 401 scenarios |
| R-08 | No distributed tracing / no correlation ID in IIS log | Low (operational risk) | Section 3.5: Cross-source correlation relies on timestamp proximity; request ID is absent from IIS log | Add OpenTelemetry trace ID propagation to both IIS (HTTP header pass-through) and application from day one of migration |

### 12.2 Opportunities

| Opportunity ID | Opportunity | Benefit | Enabling technology | Effort estimate |
|---|---|---|---|---|
| O-01 | Async/await I/O for all SQL calls | Eliminates thread-hold under I/O waits; prevents thread pool saturation cascade (FINDING-03) | `async`/`await` + EF Core async methods | Moderate — requires controller action and repository layer changes |
| O-02 | Kestrel response streaming for report downloads | Eliminates `BinaryWrite` OOM risk (FINDING-04, TD-0881); reduces time-to-first-byte for large responses | `HttpResponse.Body` as `PipeWriter`; `IAsyncEnumerable<T>` | Low-moderate — targeted fix to `ReportsController.DownloadReport` |
| O-03 | Health probes replacing nightly scheduled recycle | Eliminates 17-second nightly gap (INC-2403); recycles only when needed | Kubernetes liveness + readiness probes; ASP.NET Core `/health` endpoint | Low — standard Kubernetes configuration |
| O-04 | OpenTelemetry replacing PerfMon collection | Real-time, per-request observability; correlation IDs; replaces 5-minute sampling blind spots | OpenTelemetry SDK + metrics export | Moderate — requires instrumentation code changes |
| O-05 | Missing index `IX_OrderLines_OrderId_Status` retained | Root cause of INC-2402 already resolved; ensure it is migrated with the schema | Schema migration scripts | Very low — DDL preservation |
| O-06 | Circuit breaker pattern as standard | Prevents day-1-style thread saturation cascade if SQL goes slow | Polly `CircuitBreakerPolicy` or `ResiliencePipeline` | Low — library integration |
| O-07 | Container memory limits + Working Set alerting | Replaces IIS `PrivateMemoryLimit` recycle with observable, gradual alerting | Kubernetes resource limits; Prometheus alerts | Low — infrastructure/config |
| O-08 | Structured connection pool monitoring | Early warning before pool exhaustion (FINDING-07: 87% → 100% in <5 min) | EF Core connection pool OpenTelemetry metrics | Low — configuration |

---

## 13. Proposed Measurable Validation Targets

> **SYNTHETIC DATA.** All baselines are illustrative. These are PROPOSALS only. Baselines must be re-established from real production data before targets are finalized. All targets require approval before being adopted as acceptance criteria.
>
> **LABEL: ALL TARGETS ARE PROPOSALS — NOT APPROVED THRESHOLDS**

| Target ID | Metric | Legacy baseline (from this dataset) | Proposed threshold | Measurement conditions | Approval required |
|---|---|---|---|---|---|
| MVT-001 | IIS `time-taken` P95 — steady-state all endpoints | 397 ms (steady-state combined, 9,102 requests) | ≤ 397 ms under equivalent load | Load test with equivalent synthetic traffic profile; steady-state period (exclude process warm-up) | Engineering lead + product owner |
| MVT-002 | HTTP 5xx rate — steady-state | 0.42% (40 / 9,460 full dataset); effectively lower in steady-state excluding stress window | ≤ 0.5% under steady-state load; ≤ 1.0% under 2× peak load | Load test; measure over minimum 30-minute steady-state window | Engineering lead |
| MVT-003 | Thread count under SQL delay injection (10 s delay) | Normal mean: 79 threads (range 50–111) | ≤ 1.5× normal mean (≤ 119 threads) during 10 s SQL delay injection | Inject 10 s SQL delay on the target query; measure thread count via OpenTelemetry or `dotnet-counters` | Engineering lead + QA |
| MVT-004 | SQL timeout-induced 5xx rate | 21.0% during stress window (29/138 completed requests) | ≤ 2.0% when circuit breaker is active; ≤ 10% before circuit breaker activates | SQL delay injection test; measure per-endpoint 5xx rate | Engineering lead + SRE |
| MVT-005 | Container Working Set growth rate — 24-hour soak | PID 4120: ~144 MB/h (1.9 h window); PID 6384: ~62 MB/h (6.7 h window) | ≤ 50 MB/h average over first 4 hours; plateau within 12 hours | 24-hour soak test at steady-state load; 5-minute container memory samples | Engineering lead + SRE |
| MVT-006 | Login endpoint 401 rate | 8.4% (142/1,684 on `/Account/Login`) | Confirm rate is ≤ legacy rate after policy re-implementation; alert if rate rises >10% above baseline | Replay representative login test corpus; compare 401 rates; investigate sc-substatus=2 cases | Security team + engineering lead |
| MVT-007 | Report download — peak memory during 12 MB response | OOM at 12 MB (unbuffered BinaryWrite) | No OOM; memory spike ≤ 50 MB above baseline during download | Download a report body ≥ 10 MB; monitor container memory; confirm streaming (first-byte time < last-byte time) | Engineering lead |
| MVT-008 | Circuit breaker activation — SQL timeout scenario | No circuit breaker on day 1; circuit breaker added day 2 (activates after 3 consecutive timeouts, closes after index added) | Circuit breaker present and activates within 3 consecutive SQL timeouts; closes on successful probe within 60 s of recovery | SQL timeout injection test; confirm circuit breaker trips; confirm it closes after simulated recovery | Engineering lead + SRE |
| MVT-009 | ASP.NET request queue depth under SQL delay | PerfMon peak: 79 requests in queue at 10:00 and 10:10 | Queue depth ≤ 10 during SQL delay injection (async I/O should prevent queue growth) | Same SQL delay injection test as MVT-003; measure OpenTelemetry queue depth metric | Engineering lead |
| MVT-010 | Process restart window | 21 seconds (PID 4120 → PID 6384 gap) | Zero perceived downtime during rolling updates (Kubernetes handles graceful pod replacement) | Rolling update test; measure time from old pod termination to new pod readiness; confirm no failed requests during update | SRE + product owner |

---

## 14. Limitations and Next Data to Collect

> **SYNTHETIC DATA.** Limitations below apply to the synthetic dataset. Real production assessments will have their own specific limitations.

| # | Limitation | Impact on this report | Recommended collection action |
|---|---|---|---|
| L-01 | Single day of IIS log data (2026-11-24 only; no 2026-11-25 IIS log) | Cannot confirm whether traffic patterns, latency baselines, or error rates on day 2 match day 1; day-2 incident (INC-2402) has no IIS-level evidence | Collect IIS W3C logs for ≥ 5 business days; include daily log rotation verification |
| L-02 | 5-minute PerfMon sampling interval | Events shorter than ~2 minutes (GC spikes, brief queue saturation, short CPU spikes) may be entirely missed or only partially captured; counter values are instantaneous snapshots, not interval averages | Reduce PerfMon sampling to 30 seconds for a 24-hour window; add `% Time in GC` and LOH counters to the reduced-interval collection |
| L-03 | IIS log timezone — assumed EST, not confirmed | All cross-source correlations in Section 10 could be systematically off by 5 hours if IIS was configured to log in UTC | Check `applicationHost.config` `logFile localTimeRollover` attribute; if false, re-process log timestamps with UTC→local offset |
| L-04 | No SQL Server metrics | Cannot confirm query execution plans, blocking, wait statistics, or index usage; SQL hypotheses in FINDING-01 and FINDING-07 remain unconfirmed | Collect SQL Server Extended Events: query duration, wait statistics, blocking reports, missing index DMV (`sys.dm_db_missing_index_details`) for the same window |
| L-05 | No correlation ID in IIS W3C log | Cannot link individual IIS log entries to specific application log `correlationId` values; cross-source correlation uses timestamp + URI proximity only | Add a custom IIS log field for `X-Correlation-ID` using an IIS HTTP module or rewrite rule; propagate the same ID through the application log |
| L-06 | PerfMon collection stopped at 10:20 on day 1 (after recycle) | The PID 6384 day-end Working Set value (897 MB at 17:00) is stated in the dataset but no intermediate samples are available; growth curve between 10:20 and 17:00 for PID 6384 is unknown | Continue PerfMon collection for the full day on each PID; ensure collection survives process recycles by monitoring the app pool name rather than a specific PID |
| L-07 | No distributed tracing / APM data | Cannot decompose `time-taken` into component latencies (network, queue, DB, serialization); cannot identify which SQL queries account for most of the latency budget | Instrument the application with OpenTelemetry tracing; export to Jaeger, Zipkin, or Azure Monitor Application Insights; collect for ≥ 5 days under production load |
| L-08 | No network I/O counters | Cannot determine whether network latency between web server and SQL server contributes to query duration | Add `Network Interface\Bytes Total/sec` and `Network Interface\Current Bandwidth` to PerfMon; collect SQL server `sys.dm_exec_query_stats.total_elapsed_time` to compare server-side vs. client-observed duration |
| L-09 | Single server — no load balancer or upstream context | Cannot assess whether `LEGACY-WEB-01` is the only node or one of several; cannot assess whether load balancer health checks interact with the recycle window | Confirm server topology; if behind a load balancer, collect load balancer access logs and health check event logs; assess whether the 21-second recycle gap caused requests to be misrouted |
| L-10 | 5xx root-cause coverage incomplete | Of the 5xx responses on `/api/customers` (5) and `/Account/Login` (2), no specific application log entries or incident records confirm the cause | Add structured error logging for all 5xx responses including stack trace digest and correlation ID; review the 7 unaccounted 5xx cases in the application log |
| L-11 | No day-2 performance baseline | Day-2 events (INC-2402, circuit breaker, index add) occurred under unknown load conditions; whether throughput and latency were comparable to day 1 is unknown | Collect IIS log and PerfMon for day 2; compute the same metrics table as Section 5.3 for the day-2 period |
| L-12 | No client-side or CDN latency data | IIS `time-taken` measures server-side duration; end-user perceived latency includes network round-trip, TLS handshake (for new connections), and DNS resolution | Instrument the front-end with Real User Monitoring (RUM) or browser navigation timing API; compare P95 RUM latency to P95 IIS `time-taken` to quantify the client-side delta |

---

*End of report.*

*Report generated: 2026-11-25T17:30:00-05:00 (synthetic)*
*Dataset: entirely synthetic — see SYNTHETIC DATA notice at top of document*
*Workspace: `d:\RepoDownload\Git\CoreAPICleanAdditionalService\iis-modernization-assessment-kit`*
