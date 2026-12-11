# Data Quality Report — IIS Modernization Assessment Kit

> **⚠ SYNTHETIC DATA NOTICE**
> All data files in this assessment kit are **synthetic examples** created for demonstration purposes. No real production traffic, real user data, or real infrastructure metrics are present. The Windows event messages themselves contain the string `(synthetic example)` confirming this. All IP addresses are from RFC 5737 documentation ranges (192.0.2.0/24). All timestamps, error messages, and incident records are fabricated. This report evaluates the **internal consistency and analytical usefulness** of the synthetic dataset — not the health of any real system.

---

## 1. File Inventory

| File | Format | Encoding | First Timestamp | Last Timestamp | Data Rows | Parse Errors | SHA-256 (prefix) | Notes |
|---|---|---|---|---|---|---|---|---|
| `mock-data/iis-w3c/u_ex261124.log` | IIS W3C Extended Log | ASCII (W3C standard) | 2026-11-24 08:00:03 | 2026-11-24 16:59:55 | 9,460 | 0 | `20b5d3b06b2260c2` | Date/time in server local time — no UTC offset |
| `mock-data/perfmon/perfmon-samples.csv` | PerfMon CSV export | UTF-8 with BOM | 2026-11-24T08:00:00 | 2026-11-24T17:00:00 | 1,635 (15 counters × 109 timestamps) | 0 | `767be8dd48b2bd6e` | Spans two w3wp PIDs (4120 and 6384) |
| `mock-data/event-logs/windows-events.json` | JSON (WEF/EVTX export) | UTF-8 | 2026-11-24T08:00:14-05:00 | 2026-11-25T14:13:20-05:00 | 17 events | 0 | `876dc86dc01bdeab` | Explicit -05:00 offsets; spans 2 days |
| `mock-data/application-logs/application.log` | Structured text log | UTF-8 | 2026-11-24 08:00:14 -0500 | 2026-11-25 14:35:17 -0500 | 52 entries | 0 | `da3055b52005edfb` | 15 INFO, 20 WARN, 17 ERROR |
| `mock-data/incidents/incidents.csv` | CSV | UTF-8 | — | — | 5 incidents (1 header row) | 0 | `ae85b634e7f9adc6` | No timestamps in records; dates embedded in description fields |

All five files parsed without errors. No truncated lines, no BOM anomalies, no malformed JSON, no mismatched column counts, and no duplicate header rows were detected.

---

## 2. Timezone Handling

### IIS W3C Log
IIS W3C logs record server local time by default and do **not** embed a UTC offset in the log file itself. The `u_ex261124.log` file follows this convention: all 9,460 `date` and `time` field values are plain server local time with no offset indicator.

**Assumed timezone: EST (UTC-5)**, based on consistency with the other three time-aware sources in this dataset:
- Windows events carry explicit `-05:00` offsets.
- Application log entries carry `-0500` offsets.
- Incident timestamps align with EST-relative event times.

**Risk if the assumption is wrong:** If the IIS server were actually running in UTC or another timezone, the computed correlation between IIS log entries and timestamped events in the other files would be systematically off. For example, correlating the `10:00:03` SqlException from the application log with IIS log entries near `10:00` relies entirely on this shared timezone assumption. A 1-hour offset error would displace 9,460 records and invalidate all cross-source time-window analysis.

**Mitigation for production data collection:** Confirm the server's configured timezone via `tzutil /g` or by reading the `TimeZoneKeyName` registry value, and record it in the collection metadata. Alternatively, configure IIS logging to include the `x-forwarded-for` or use a sidecar that stamps UTC.

---

## 3. IIS W3C Log Quality

### Field Declaration
The `#Fields` directive appears exactly once at the top of the file and is not repeated or changed mid-file. The declared fields are:

```
date  time  s-ip  cs-method  cs-uri-stem  cs-uri-query  s-port  cs-username
c-ip  cs(User-Agent)  cs(Referer)  sc-status  sc-substatus  sc-win32-status
time-taken  sc-bytes  cs-bytes
```

This is a complete and well-structured field set. The inclusion of `sc-substatus`, `sc-win32-status`, `sc-bytes`, and `cs-bytes` beyond the IIS minimum default is an improvement over a v1 dataset that lacked substatus detail.

### Content Observations

**Sub-status and Win32 status codes:** For the majority of responses, `sc-substatus` and `sc-win32-status` are both `0`, which is correct for successful and standard error responses. The dataset correctly models the two non-trivial cases:
- `401` responses carry `sc-substatus=2` and `sc-win32-status=5` (ACL access denied — the authenticated request was not authorized by the ACL, not merely unauthenticated).
- `304` responses carry `sc-substatus=0` and `sc-win32-status=0` (correct — 304 is a cache hit, no error condition).

**cs-uri-query field:** The query string field is `-` (empty) for all endpoints except `GET /reports/daily`, which always carries `range=day&region=north`. This is internally consistent and realistic — report endpoints commonly accept range parameters while API and authentication endpoints typically encode parameters in the request body or path.

**User-Agent variety:** Four distinct User-Agent strings are present: three representing real browser traffic and one load test agent (`Mozilla/5.0+(compatible;+LoadTestAgent/2.1;+http://loadtest.internal)`). The load test agent string is clearly identifiable and can be filtered from production user experience metrics if needed.

**cs-username:** The field is `-` for most requests, which is correct for anonymous or bearer-token-authenticated endpoints. The value `CORP\svc-orders` appears on 157 successful `POST /Account/Login` requests, representing a service account that authenticates via IIS Windows Authentication on the login endpoint. This is consistent with IIS behavior where `cs-username` is populated only after authentication succeeds.

**cs(Referer):** Always `-`. Consistent with an internal API surface where browser-initiated referrers are not expected.

**s-ip and s-port:** `s-ip` is always `10.10.2.15` and `s-port` is always `443`. Single-server, single-binding dataset — no multi-site or multi-port complexity.

**Client IP distribution:** All client IPs fall within `192.0.2.0/24` (RFC 5737 documentation range), confirming the synthetic nature of the data. Approximately 60 distinct IPs are present with weighted repeat patterns, producing a realistic Poisson-distributed arrival pattern rather than uniform spacing. This is a meaningful quality property: Poisson arrivals allow meaningful percentile and burst analysis that uniform arrivals would not.

**Coverage:** The log spans 2026-11-24 08:00:03 to 16:59:55 — a 540-minute window covering the full business day present in the dataset. There are no coverage gaps (missing time blocks, log rotation artifacts, or zero-record hours). All significant events identified in other sources — the 10:00 stress window, the 14:22 OOM event — fall within this window.

---

## 4. PerfMon Data Quality

### Counter Availability

| Counter | Category | Present in Dataset | New vs v1 |
|---|---|---|---|
| `\Processor(_Total)\% Processor Time` | CPU | ✓ | — |
| `\Process(w3wp)\% Processor Time` | CPU | ✓ | **NEW** |
| `\Process(w3wp)\Working Set - Private` | Memory | ✓ | — |
| `\Process(w3wp)\Private Bytes` | Memory | ✓ | — |
| `\Process(w3wp)\Thread Count` | Threading | ✓ | — |
| `\Process(w3wp)\Handle Count` | Resources | ✓ | **NEW** |
| `\ASP.NET Applications(__Total__)\Requests/Sec` | Throughput | ✓ | — |
| `\ASP.NET Applications(__Total__)\Requests In Application Queue` | Throughput | ✓ | — |
| `\ASP.NET\Requests Rejected` | Throughput | ✓ | **NEW** |
| `\Web Service(_Total)\Current Connections` | Network | ✓ | — |
| `\.NET CLR Memory(w3wp)\% Time in GC` | GC | ✓ | — |
| `\.NET CLR Memory(w3wp)\Large Object Heap size` | GC | ✓ | — |
| `\.NET CLR Memory(w3wp)\# Gen 0 Collections` | GC | ✓ | **NEW** |
| `\.NET CLR Memory(w3wp)\# Gen 1 Collections` | GC | ✓ | **NEW** |
| `\.NET CLR Memory(w3wp)\# Gen 2 Collections` | GC | ✓ | **NEW** |
| HTTP.sys request queue depth | Queue | ✗ | Missing |
| SQL connection pool counters | Database | ✗ | Missing |
| Process-level network I/O | Network | ✗ | Missing |

All 15 counters present in the dataset parsed cleanly across all 109 timestamps, producing 1,635 data rows with 0 parse errors. The five new counters (marked above) provide meaningfully improved coverage over the v1 dataset, particularly the process-level CPU counter (`\Process(w3wp)\% Processor Time`) which allows attribution of host CPU consumption to the w3wp process specifically, and the generation-level GC counters which distinguish collection frequency by generation.

### PID Lifecycle Correctness

The dataset correctly models a w3wp process recycle:

| PID | First Sample | Last Sample | Sample Count | Rows |
|---|---|---|---|---|
| 4120 | 08:00:00 | 10:15:00 | 25 | 375 (25 × 15) |
| 6384 | 10:20:00 | 17:00:00 | 84 | 1,260 (84 × 15) |

The recycle event (WAS event 5074) occurred at 10:17:42, with the new process starting at 10:18:03. PerfMon captures the new PID at the next 5-minute boundary (10:20:00). The 5-minute gap between PID 4120's last sample (10:15:00) and PID 6384's first sample (10:20:00) is a natural consequence of the sampling interval, not a data gap.

### Cumulative Counter Semantics

The cumulative counters (`\ASP.NET\Requests Rejected`, `\# Gen 0 Collections`, `\# Gen 1 Collections`, `\# Gen 2 Collections`) correctly reset to low values at the start of PID 6384 at 10:20:00. This is expected behavior: each process instance has its own counter instance, and Windows Performance Monitor reports per-instance cumulative counts from that instance's start. Analysts who attempt to sum or diff these counters across the PID boundary without accounting for the reset will produce incorrect totals.

The `\Web Service(_Total)\Current Connections` counter is host-level (HTTP.sys / IIS service, not per-process) and does **not** reset at the recycle. This is also correct behavior and must be handled differently from process-level counters in any automated analysis.

### 5-Minute Sampling Limitation

All 109 timestamps are separated by exactly 5 minutes. Events that occur between samples — including the recycle itself (10:17:42), the connection pool reaching its limit (10:00:04), and the OOM exception (14:22:09) — are not visible in the PerfMon data. The stress window between 10:00 and 10:15 is captured by four sample points, which is sufficient for order-of-magnitude characterization but insufficient for sub-minute analysis. For production data collection, a 1-minute or 30-second interval during suspected incident windows is recommended.

### Missing Counters

Three counter categories that would materially improve analysis are absent from this dataset:
- **HTTP.sys request queue depth** — would show whether requests were queuing at the kernel level before reaching ASP.NET, distinguishing kernel-queue saturation from ASP.NET-queue saturation.
- **SQL connection pool counters** — the application log provides indirect evidence of pool exhaustion, but no PerfMon counter (`\System.Data.SqlClient\NumberOfPooledConnections` or similar) is present to corroborate it.
- **Process-level network I/O** — would allow quantification of response payload sizes and bandwidth, relevant to the 12MB report download anomaly.

---

## 5. Windows Event Log Quality

The file contains 17 events with 0 parse errors, spanning 2026-11-24T08:00:14-05:00 to 2026-11-25T14:13:20-05:00. All timestamps carry explicit `-05:00` UTC offsets, making this the most timezone-reliable source in the dataset.

**Event ID distribution:**

| Event ID | Meaning | Count |
|---|---|---|
| 5186 | Worker process start (WAS) | 3 |
| 5009 | New worker process created (WAS) | 2 |
| 5074 | Application pool recycle (WAS) | 2 |
| 1026 | .NET Runtime error | 3 |
| 1309 | ASP.NET unhandled exception warning | 7 |

The WAS events (5074 → 5186 → 5009) correctly appear in pairs for each recycle, and the event sequence is internally consistent with the PerfMon PID transitions and application log entries. The 10:17:42 recycle triggered by private memory limit is documented with the exact values (`private bytes=2053 MB`, `limit=2000 MB`) in event 5074, providing ground truth that confirms the application log warning at 10:16:14 and the PerfMon Private Bytes peak of 2108MB at 10:10.

All event messages contain the string `(synthetic example)`, which explicitly confirms the dataset is not derived from a real system.

The 17-event count is small. For a production assessment dataset, a larger event log spanning multiple weeks would provide better signal on recycle frequency, recurring exceptions, and application pool health trends.

---

## 6. Application Log Quality

**Entry count by level:**

| Level | Count |
|---|---|
| INFO | 15 |
| WARN | 20 |
| ERROR | 17 |
| **Total** | **52** |

All 52 entries carry `-0500` UTC offsets, consistent with the Windows events and incident records. Zero parse errors were detected.

**What is well-documented in this log:**
- Application startup and cache warm-up timings for both PID 4120 (2638ms) and PID 6384 (2771ms)
- SQL slow-query warnings with explicit `durationMs` values throughout the day (1077ms to 1842ms)
- Connection pool utilization at 09:55:22 (87/100) and 10:00:04 (100/100)
- Thread-pool saturation at 10:04:49 with exact thread counts (`workerThreads=198`, `availableWorkerThreads=4`, `pendingWorkItems=74`)
- Private memory approaching limit at 10:16:14 (`privateMB=1998`, `limitMB=2000`)
- Recycle signal at 10:17:43
- Report payload size at 14:21:58 (`12,582,912 bytes`)
- OutOfMemoryException with class and method at 14:22:09
- Circuit breaker state changes with timestamps (opened 14:16:04, closed 14:35:17 on 25-Nov)
- `orderId` values are `[REDACTED]` in all slow SQL entries — appropriate for a dataset intended to be shareable

**What is still absent from this log:**
- SQL query text or parameterized query identifiers (would confirm which query plan is being used)
- Stack traces for the ERROR entries beyond the class/method name
- HTTP response codes at the application layer (must be inferred from IIS log)
- Correlation IDs or trace IDs linking application log entries to specific IIS log requests
- Memory allocation context for the OOM (heap dump or allocation trace)
- Database server metrics at the time of the timeouts

---

## 7. Incident Record Quality

The incidents file contains 5 records (1 header row, 5 data rows) with 0 parse errors.

| Incident | Priority | Date | Title | Confirmed Root Cause | Suspected But Unconfirmed |
|---|---|---|---|---|---|
| INC-2401 | P2 | 2026-11-24T10:02:00 | Order API 500 errors | SQL timeout confirmed | SQL blocking NOT confirmed; could be connection pool exhaustion, thread saturation, or other contention |
| INC-2402 | P1 | 2026-11-25T14:10:00 | Order submission timeout | Missing index `IX_OrderLines_OrderId_Status` confirmed and added | Whether the same missing index caused INC-2401 is plausible but not proven |
| INC-2403 | Change | 2026-11-25T02:00:00 | Planned nightly recycle | Scheduled recycle confirmed; no customer impact | — |
| INC-2404 | P3 | 2026-11-24T09:03:00 | Transient SQL connection failure | Auto-retry succeeded at 09:03:28 (1451ms gap); no customer impact | Underlying cause of the initial failure is not documented |
| INC-2405 | P3 | 2026-11-24T14:22:00 | OutOfMemoryException in report download | Code defect: `HttpResponse.BinaryWrite` allocates full byte array; workaround (5MB limit, 413 response) applied; tech debt TD-0881 logged | Whether similar large payloads exist on other report endpoints is not assessed |

The incident records are internally consistent with the application log and event log. INC-2402 provides the clearest causal chain in the dataset: missing index → full table scan → 30-second query timeout → circuit breaker activation → index added online → circuit breaker closed. INC-2401 describes a correlated outcome (500 errors following SQL timeout) but stops short of confirming the full causal mechanism, which is appropriate given the available evidence.

---

## 8. Known Limitations Summary

| Limitation | Affected Sources | Impact on Analysis |
|---|---|---|
| IIS W3C timezone unconfirmed (assumed EST/UTC-5) | `u_ex261124.log` | Cross-source time correlation has ±0 to ±hours error depending on actual server timezone |
| No IIS log for 2026-11-25 | `u_ex261124.log` | Day-2 user-facing impact of INC-2402 (P1) cannot be measured from IIS data |
| 5-minute PerfMon sampling interval | `perfmon-samples.csv` | Sub-minute events (recycle, OOM, pool exhaustion) are not captured; stress window has only 4 sample points |
| No SQL server metrics | All sources | Connection pool exhaustion and query plan changes are inferred from application log only |
| No HTTP.sys queue depth counter | `perfmon-samples.csv` | Cannot distinguish kernel-queue vs ASP.NET-queue saturation |
| No process-level network I/O counter | `perfmon-samples.csv` | Bandwidth impact of large report payloads cannot be quantified from PerfMon |
| No correlation IDs in application log | `application.log` | Cannot link specific IIS log requests to specific application log entries |
| `orderId` values redacted | `application.log` | Cannot cross-reference specific orders with IIS log entries or database records |
| All `c-ip` values are RFC 5737 documentation addresses | `u_ex261124.log` | Geographic analysis and real client distribution are not possible |
| Dataset is explicitly synthetic | All sources | Findings describe a plausible but constructed scenario; no real system baseline exists |
| Windows event count is small (17 events) | `windows-events.json` | Recycle frequency trends and recurring exception patterns require a longer observation window |
| PerfMon covers only 2026-11-24 | `perfmon-samples.csv` | Day-2 PerfMon profile for PID 7812 is not available |
