# Design: IIS-hosted application baseline analyzer

## 1. Proposed architecture

```text
Input files
  |-- IIS W3C logs
  |-- PerfMon CSV exports
  |-- Windows event exports (CSV/JSON/text)
  |-- Application logs
  |-- Incident tickets (CSV/JSON)
        |
        v
[File inventory + format detection]
        |
        v
[Parsers] ---> [Parse errors / data-quality ledger]
        |
        v
[Normalized event and metric model]
        |
        +--> Request analytics
        +--> Runtime/resource analytics
        +--> Reliability/event analytics
        +--> Incident analytics
        |
        v
[Time-window correlation engine]
        |
        v
[Evidence & confidence evaluator]
        |
        v
[Markdown + CSV + optional charts]
```

## 2. Suggested normalized models

### RequestRecord
- TimestampUtc
- Method
- UriStem (query string excluded from reports)
- StatusCode, SubStatus, Win32Status
- TimeTakenMs
- BytesSent, BytesReceived
- ClientIpHash or redacted indicator (never raw in standard report)
- SourceFile, SourceLine

### CounterSample
- TimestampUtc
- Machine
- AppPool
- ProcessId
- CounterPath
- CounterValue
- Unit
- SourceFile, SourceRow

### OperationalEvent
- TimestampUtc
- Source (System/Application/AppLog/Incident)
- EventType
- Severity
- EventId (if available)
- AppPool, ProcessId
- MessageRedacted
- SourceFile, SourceLine

### Finding
- Id, Title, Category
- Observation
- Evidence[]
- Calculation
- Confidence
- Hypotheses[]
- Recommendation
- ValidationMethod

## 3. Calculation rules
- Request rate = requests in bucket / bucket duration in seconds.
- Error rate = count(status >= 500) / total requests; report 4xx separately.
- Percentiles use a documented method consistently (recommend nearest-rank or an explicitly named quantile method).
- `time-taken` values are milliseconds. Do not call them server execution time.
- CPU must be sourced from a percentage counter or calculated from raw process CPU deltas with processor count and elapsed time documented.
- Memory values must retain their units and counter meaning. Working Set and Private Bytes are not interchangeable.
- Counter rates must be calculated using correct rate-counter semantics; do not average cumulative counters as if they were rates.
- Treat missing samples and process restarts as gaps, not zero values.
- Do not calculate “current concurrency” from completed W3C log rows. Use live connection/in-flight/queue counters if available.
- A recycle may reset counters and change PID. Segment the time series by PID/app-pool generation.

## 4. Correlation strategy
- Default bucket: 1 minute for request metrics; preserve original counter sample interval.
- Default event correlation: +/- 5 minutes.
- Join on timestamp and app-pool/process identity where possible.
- If identity is unavailable, label correlation as host-level and lower confidence.
- Show event/sample counts and missing-data gaps.
- Temporal proximity alone does not prove root cause.

## 5. Important interpretation cautions
- IIS `time-taken` includes more than application code execution and can be influenced by network/client response behavior.
- W3C logs record completed requests; slow requests still in flight may not yet appear.
- `ASP.NET Applications\Requests/Sec` may be absent, application-instance scoped, or affected by app initialization.
- `Requests in Application Queue` and HTTP.sys queue counters are different measures; identify the exact counter path.
- `% Time in GC` is a sampled CLR counter and can be misleading with sparse sampling.
- Gen collection counters may be cumulative counts or rates depending on exact counter path; preserve original counter definition.
- LOH size and heap size should be interpreted alongside allocation, GC, and post-GC trends.
- CLR counters for .NET Framework cannot be compared one-to-one with modern .NET runtime counters. Map concepts, not names.
- App pool recycle events may be planned (schedule/configuration) or unplanned (failure/health/idle/configuration); classify only when evidence supports it.

## 6. Modern .NET comparison
Run equivalent business scenarios and comparable load profiles against legacy and modern systems. Compare:
- Same endpoint mix, payload sizes, authentication path, dependency topology, data volume, and warm-up policy.
- Same measurement window and load-generation configuration.
- Throughput at a defined error and latency SLO.
- P50/P95/P99 latency.
- CPU per request and memory per instance.
- Queue depth, thread-pool behavior, GC allocation/heap metrics, and dependency latency.
- Error rate, recovery time, restart/recycle behavior, and availability.

Do not compare a legacy IIS server's total CPU to a modern service's CPU without normalizing hardware, instance count, workload, and capacity.
