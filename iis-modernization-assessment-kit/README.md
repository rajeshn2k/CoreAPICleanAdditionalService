# IIS-to-Modern .NET Modernization Assessment Kit

This is a **synthetic training dataset** and Kiro Specification-Driven Development starter kit. It is designed to demonstrate evidence-based assessment of an IIS-hosted ASP.NET/.NET Framework application before migration.

## Contents
- `.kiro/specs/iis-modernization-assessment/`: Kiro requirements, design, and implementation tasks.
- `mock-data/`: IIS W3C logs, PerfMon-style CSV samples, Windows event samples, application logs, and incident tickets.
- `prompts/analyze-iis-mock-data.md`: ready-to-use Kiro analysis prompt.

## Important
All records, IP addresses, hostnames, application names, timings, counters, and incidents are fabricated. They are internally coherent examples, not production telemetry. Do not use them as sizing evidence. Replace them with approved exports from the actual environment before making migration decisions.

## Suggested Kiro workflow
1. Open this folder as the Kiro workspace.
2. Review `.kiro/specs/iis-modernization-assessment/requirements.md`.
3. Ask Kiro to review the spec and identify ambiguities.
4. Use the analysis prompt in `prompts/analyze-iis-mock-data.md`.
5. Require every finding to cite its source file, time window, calculation, and confidence.
6. Repeat the analysis using production exports with secrets and personal data removed.

## Data interpretation notes
- IIS `time-taken` is in milliseconds and is not a pure application execution-time measurement. It can include time spent across request processing and response transmission.
- W3C logs contain completed requests; they do not directly reveal in-flight concurrency or queue depth.
- PerfMon samples are point-in-time counter observations. Counter names and instance names vary by Windows/IIS/.NET version and configuration.
- Process counters must be mapped to the correct `w3wp` PID/app-pool instance. PID changes after recycle.
- `ASP.NET Applications` counters can be application-instance scoped and may not be present or correctly configured in every deployment.
- CLR counters apply to .NET Framework CLR processes; they will not exist in the same form for modern .NET.
- Do not infer a memory leak from one rising series. Compare post-GC baselines across comparable workload windows and account for app-pool recycles.
- Do not infer thread-pool starvation from queue growth alone. Correlate request latency, thread count, CPU, dependency timings, and runtime events.
- IIS W3C client IP fields are sensitive. The synthetic data uses documentation-range addresses.
