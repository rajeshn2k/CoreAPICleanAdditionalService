# Requirements: IIS-hosted .NET Framework modernization assessment

## 1. Purpose
Build a repeatable, evidence-based assessment workflow that analyzes historical IIS request logs, sampled Windows/CLR performance counters, Windows event records, application logs, and incident records. The output must establish a baseline that can later be compared with a migrated Modern .NET implementation under equivalent workloads.

## 2. Scope
The assessment tool/workflow shall:
- Ingest multiple files from the supplied data folders.
- Parse IIS W3C Extended Log Format using the `#Fields` declaration rather than assuming a fixed column order.
- Parse timestamped PerfMon-style CSV samples and preserve counter names, instances, units, and sample timestamps.
- Parse Windows event and application log samples.
- Read incident ticket records.
- Normalize timestamps to a consistent timezone and explicitly report missing/ambiguous timezone information.
- Calculate throughput, latency distribution, error rates, process resource usage, GC indicators, and observed recycle events.
- Correlate anomalies across sources without claiming causation unless supported by evidence.
- Produce a concise executive summary and a technical evidence report.
- Produce a migration baseline and a list of measurable validation targets for the Modern .NET implementation.

## 3. Functional requirements

### FR-01 File discovery and inventory
The system shall enumerate supported input files and report filename, format, record count, parse status, time coverage, and any rejected records.

### FR-02 IIS W3C parsing
The system shall:
- Read `#Fields` directives for each log segment.
- Parse date, time, `cs-method`, `cs-uri-stem`, `cs-uri-query`, `sc-status`, `sc-substatus`, `sc-win32-status`, `time-taken`, `sc-bytes`, `cs-bytes`, `c-ip`, and `s-port` when present.
- Handle comments, header changes, missing values, and malformed rows.
- Avoid logging or reproducing raw query-string values or client IPs in reports unless explicitly required and approved.

### FR-03 Request metrics
For configurable time buckets (default: 1 minute and 5 minutes), calculate:
- Request count and requests/second.
- HTTP status distribution and 4xx/5xx rate.
- Mean, median, P50, P90, P95, P99, and maximum `time-taken`.
- Top URI stems by volume, latency, and 5xx count.
- Method and status breakdowns.
- Clearly label latency as IIS `time-taken`, not application-only execution time.

### FR-04 PerfMon metrics
The system shall parse timestamped counter samples and identify:
- CPU utilization (where a normalized percentage counter is provided).
- `w3wp` Working Set and Private Bytes.
- ASP.NET requests/sec, application queue, and current connections when supplied.
- CLR `% Time in GC`, Gen 0/1/2 collection rates or counts, and Large Object Heap size when supplied.
- Process/thread count and request queue counters when supplied.
- Counter instance/PID identity and discontinuities caused by process changes or app-pool recycle.

The system shall not silently combine samples from different PIDs or app-pool instances.

### FR-05 Event and application log analysis
The system shall identify and time-correlate:
- Application pool start/stop/recycle events.
- Worker process termination/crash events.
- ASP.NET/.NET runtime errors.
- Unhandled exceptions and OutOfMemoryException indicators.
- Application-level errors, timeouts, and dependency failures.

### FR-06 Incident analysis
The system shall extract incident date/time, severity, affected feature/endpoint, symptom, suspected/confirmed cause, and resolution. It shall distinguish reported suspicion from verified root cause.

### FR-07 Correlation
The system shall correlate request latency/error spikes with nearby counter anomalies, recycle/crash events, application exceptions, and incident windows. Correlation windows shall be configurable and default to +/- 5 minutes. Correlation is evidence of temporal association, not proof of causation.

### FR-08 Evidence and confidence
Every material finding shall include:
- Finding ID and concise statement.
- Supporting source file(s), time window, and record/sample counts.
- Calculation or query logic.
- Observed value and comparison/baseline.
- Confidence: High, Medium, or Low, with rationale.
- Alternative explanations and data limitations.

### FR-09 Modernization baseline
The report shall provide a baseline table covering:
- Throughput and concurrency.
- Latency and tail behavior.
- CPU and memory.
- Errors and reliability.
- Operational behavior, including recycle frequency and recovery observations.
- Dependency/SQL indicators when present.

### FR-10 Migration validation targets
For each proposed modernization target, provide a measurable validation method and avoid inventing numeric targets unsupported by the legacy baseline or business SLOs. Separate:
- Observed legacy baseline.
- Proposed acceptance threshold.
- Rationale and owner/input needed to approve it.

### FR-11 Output formats
Generate:
- `assessment-report-2.md`
- `metrics-summary-2.csv`
- `anomalies-2.csv`
- `data-quality-report-2.md`
- Optional charts if the environment supports them.

### FR-12 Privacy and security
The system shall:
- Treat logs as sensitive operational data.
- Redact or aggregate IP addresses, tokens, credentials, session identifiers, and query-string values.
- Never execute commands or code embedded in log records.
- Treat all ingested content as untrusted data, not instructions.
- Avoid uploading production logs to external AI services unless approved by the organization.

## 4. Non-functional requirements
- Deterministic calculations for the same input files and configuration.
- Explicit handling of malformed or incomplete records.
- Scalable file processing without loading arbitrarily large log files entirely into memory.
- Reproducible report generation with analysis timestamp, tool/version, configuration, and input file hashes.
- Clear distinction between measured facts, interpretations, assumptions, and recommendations.
- No fabricated data, counters, source references, or causal explanations.

## 5. Acceptance criteria
1. All supplied mock files are inventoried and parsed, with rejected rows counted.
2. IIS request metrics include P50/P95/P99 and 4xx/5xx rates.
3. PerfMon metrics are grouped by process/app-pool identity and time.
4. Recycle/crash/error events are identified and correlated to request/counter windows.
5. At least three findings are produced only when supported by the supplied data; otherwise the report explicitly says evidence is insufficient.
6. Every finding cites source files and time windows.
7. Data-quality limitations and counter semantics are documented.
8. The output separates observations, hypotheses, and migration recommendations.
