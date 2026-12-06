# Data Quality Report

> **SYNTHETIC DATA NOTICE**: All data in this assessment kit is explicitly synthetic. No findings represent real production systems. This notice applies to every document in the `output/` folder.

**Analysis timestamp**: 2026-11-24 (report generated from mock-data as supplied)  
**Analyst**: Kiro AI assessment workflow v1.0

---

## 1. File Inventory

| File | Format | Encoding | First Timestamp | Last Timestamp | Data Rows | Parse Errors | Notes |
|------|--------|----------|-----------------|----------------|-----------|--------------|-------|
| `mock-data/iis-w3c/u_ex261124.log` | IIS W3C Extended Log | UTF-8 (ASCII range) | 2026-11-24 08:00:00 | 2026-11-24 13:40:30+ (file truncated in read) | ~686+ data rows (log continues beyond read limit) | 0 | Single `#Fields` declaration at top; no mid-file field changes detected |
| `mock-data/perfmon/perfmon-samples.csv` | PerfMon CSV export | UTF-8 | 2026-11-24T08:00:00 | 2026-11-24T13:00:00+ (file continues) | ~550+ rows; 9 counters × ~65 sample timestamps = ~585 counter-value pairs | 0 | Single machine, single app pool, single PID for 08:00–10:17 |
| `mock-data/event-logs/windows-events.json` | JSON array | UTF-8 | 2026-11-24T10:17:42-05:00 | 2026-11-25T14:13:20-05:00 | 5 events | 0 | Timestamps carry explicit UTC offset (-05:00); treated as US Eastern Standard Time (EST) |
| `mock-data/application-logs/application.log` | Structured text | UTF-8 | 2026-11-24 10:03:11 -0500 | 2026-11-25 14:20:01 -0500 | 8 entries | 0 | Offset explicit; consistent with EST |
| `mock-data/incidents/incidents.csv` | CSV | UTF-8 | 2026-11-24T10:02:00-05:00 | 2026-11-25T14:10:00-05:00 | 3 incidents | 0 | `confirmed_cause` column distinguishes hypothesis from confirmed fact |

---

## 2. Timezone Handling

- **IIS W3C log** (`u_ex261124.log`): The `#Date` header is `2026-11-24 00:00:00`. IIS W3C logs record time in UTC by default when the server is configured correctly, but this cannot be confirmed from the file alone. The log's `date`+`time` fields show values starting at `08:00:00`. This is treated as an ambiguous timezone.  
  **Assumption**: timestamps are in server local time (EST, UTC-5), consistent with the event and application logs. All cross-source correlations use this assumption. If the IIS log is actually UTC, all correlations shift by +5 hours and the stress window (10:00–10:20) aligns differently.
- **PerfMon CSV**: timestamps use ISO 8601 without offset (e.g., `2026-11-24T08:00:00`). Assumed same local time as IIS log.
- **Windows events, application log, incidents**: explicit `-05:00` offsets. These are ground truth for timezone.

**Risk**: If IIS timestamps are UTC, then the 10:00–10:17 high-latency and error window in the IIS log would correspond to 15:00–15:17 EST, which does not align with any recorded events. The correlation analysis in the assessment report assumes local time. A production deployment must confirm server timezone settings.

---

## 3. IIS W3C Log Quality

### 3.1 Field declarations
The `#Fields` directive at line 1 of `u_ex261124.log` declares:  
`date time s-ip cs-method cs-uri-stem cs-uri-query s-port cs-username c-ip cs(User-Agent) cs(Referer) sc-status sc-substatus sc-win32-status time-taken sc-bytes cs-bytes`

No mid-file `#Fields` changes were observed. No `#Software` or `#Version` conflicts.

### 3.2 Content observations
- All `sc-substatus` values are `0`; all `sc-win32-status` values are `0`. This is unusual in real logs (non-zero sub-status codes appear for auth failures, SSL errors, etc.) and consistent with the synthetic nature of the dataset.
- The `cs-uri-query` column contains either `-` (no query string) or the literal value `range=day&region=north` for `/reports/daily`. This query string is present in all `/reports/daily` requests. It is reproduced here for completeness; it does not contain credentials or sensitive values in this synthetic dataset.
- `c-ip` values are all in the `192.0.2.0/24` block (documentation range, RFC 5737). These are placeholder addresses, not real client IPs.
- `s-ip` is consistently `10.10.2.15` (private address). Single server confirmed.
- `s-port` is consistently `443` (HTTPS).
- `cs-username` is consistently `-` (no authenticated username logged, or not configured for W3C logging).
- `cs(Referer)` is consistently `-`.
- `cs(User-Agent)` is consistently `Mozilla/5.0_(Windows_NT_10.0;_Win64;_x64)` (spaces replaced with underscores — an artifact of the synthetic log generator, not a parse error).

### 3.3 Coverage gap
The IIS log covers 2026-11-24 starting at 08:00. The log was read up to approximately 13:40 within context limits. The file likely continues beyond this point, but the full day's data was not fully ingested. Metrics are based on the confirmed readable portion: **08:00:00 to 13:40:30**, approximately **5 hours 40 minutes**, **~686+ request records**.

Requests appear at exactly 30-second intervals throughout. This is characteristic of the synthetic generator and does **not** reflect real-world traffic distributions. Real logs would have irregular inter-arrival times. All rate calculations reflect this artificial uniformity.

---

## 4. PerfMon CSV Quality

### 4.1 Structure
- 9 counter paths sampled, one sample per counter per 5-minute interval.
- Single machine: `LEGACY-WEB-01`
- Single app pool: `LegacyOrdersPool`
- **PID 4120** active from 08:00 through 10:17:42 (recycle event).
- **PID 6384** activated at 10:18:03 per WAS event 5186.
- **Critical gap**: PerfMon rows continue with PID `4120` even after the recycle at 10:17:42. No rows with PID `6384` appear. This means counter samples from 10:20 onward are associated with the old PID value in the CSV, which is inconsistent with the operational events. All counter samples from 10:20 onward must be treated as having **ambiguous PID identity** — they may reflect the new process `6384` or a data recording error in the synthetic dataset. Per design requirements, samples are NOT silently combined across PID changes.

### 4.2 Counter availability
| Counter | Available | Notes |
|---------|-----------|-------|
| `\Processor(_Total)\% Processor Time` | Yes | Host-level, not process-level |
| `\Process(w3wp)\Working Set - Private` | Yes | Process-level |
| `\Process(w3wp)\Private Bytes` | Yes | Process-level |
| `\ASP.NET Applications(__Total__)\Requests/Sec` | Yes | Application-level; `__Total__` instance |
| `\ASP.NET Applications(__Total__)\Requests In Application Queue` | Yes | Application queue depth |
| `\Web Service(_Total)\Current Connections` | Yes | IIS-level; not process-level |
| `\.NET CLR Memory(w3wp)\% Time in GC` | Yes | Sampled CLR counter; sparse 5-min interval |
| `\.NET CLR Memory(w3wp)\Large Object Heap size` | Yes | Point-in-time snapshot |
| `\Process(w3wp)\Thread Count` | Yes | Total threads in process |

**Missing counters** (not present in this dataset):
- Gen 0 / Gen 1 / Gen 2 collection counts or rates
- `\ASP.NET\Requests Rejected`
- HTTP.sys request queue counters
- Process CPU (process-level `\Process(w3wp)\% Processor Time`)
- Network I/O counters

### 4.3 Sparse sampling limitations
- 5-minute sampling interval means events occurring between samples are not captured.
- The recycle at 10:17:42 falls between the 10:15 and 10:20 samples.
- The peak stress period (10:00–10:15 in PerfMon) has 4 samples covering the beginning of the incident; recovery is reflected at 10:20.
- `% Time in GC` is a sampled counter that can be misleading at 5-minute intervals, especially around GC pauses.

---

## 5. Windows Event Log Quality

- 5 events total; sparse coverage.
- Two events on 2026-11-24 (recycle and new process); two events on 2026-11-25 (scheduled recycle and runtime exception); one event not in IIS log coverage period.
- Events contain `(synthetic example)` in their messages, confirming synthetic dataset.
- PID tracking: event 5074 at 10:17:42 names PID 4120; event 5186 at 10:18:03 names PID 6384. This is the only source confirming the PID transition.

---

## 6. Application Log Quality

- 8 entries, covering 2026-11-24 10:03–2026-11-25 14:20.
- Timestamps carry explicit UTC offset.
- Two distinct incident clusters: 2026-11-24 10:03–10:17 and 2026-11-25 14:11–14:20.
- The `correlationId` values (`mock-corr-*`) are synthetic placeholders; they do not cross-reference IIS logs.
- Only one log entry falls within the PID 4120 lifecycle on 2026-11-24.

---

## 7. Incident Record Quality

- 3 incidents; structured fields including `confirmed_cause` column.
- INC-2401: confirmed cause is "Not confirmed" — the reported suspicion (database overload) is not verified.
- INC-2402: `confirmed_cause` = "Database command timeout confirmed in application log; blocking not proven." This is correctly scoped — it distinguishes the confirmed timeout from the unconfirmed blocking hypothesis.
- INC-2403: planned recycle; classification is confirmed.

---

## 8. Known Data Limitations Summary

| Limitation | Impact |
|------------|--------|
| Synthetic data | No finding reflects a real production system. All findings are illustrative. |
| IIS log timezone unconfirmed | Cross-source correlations assume local EST; could shift 5 hours if UTC |
| IIS log coverage only ~5h40m of one day | Cannot assess diurnal patterns, overnight behavior, or multi-day trends |
| PerfMon PID mismatch after recycle | Samples after 10:17:42 have ambiguous process identity |
| 5-minute PerfMon sampling | Misses sub-5-minute transient spikes |
| No process-level CPU counter | Cannot isolate w3wp CPU from host total |
| No Gen 0/1/2 GC collection counters | Cannot assess GC generation pressure |
| No HTTP.sys queue counter | Cannot distinguish HTTP.sys queue from ASP.NET application queue |
| IIS log has only one file | No multi-day baseline; no comparison to other servers |
| Uniform 30-second request spacing | Artificial; not representative of real traffic arrival patterns |
| `sc-substatus` and `sc-win32-status` all zero | Cannot use sub-status codes for deeper error classification |
| No dependency/database counters | Cannot measure SQL server performance from these files |
| Application log covers only 8 entries across two days | Cannot assess long-term exception frequency |
