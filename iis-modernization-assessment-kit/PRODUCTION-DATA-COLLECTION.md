# Production data collection checklist

Before exporting real data, coordinate with the application owner, Windows/IIS administrator, security/privacy team, and DBA.

## IIS
- Export W3C logs for a representative period including normal, peak, batch, and incident windows.
- Preserve `#Fields` headers and log rotation boundaries.
- Confirm W3C logging fields include date/time, method, URI stem, status/substatus/Win32 status, time-taken, bytes, and required correlation identifiers if available.
- Avoid exporting unnecessary query strings or personal data.

## PerfMon
Collect at a suitable interval (often 15–60 seconds for a baseline; tune to avoid excessive overhead) and include:
- Processor(_Total)\% Processor Time
- Process(w3wp*)\% Processor Time, Working Set - Private, Private Bytes, Thread Count, ID Process
- ASP.NET Applications(*)\Requests/Sec and Requests In Application Queue where applicable
- Web Service(*)\Current Connections
- .NET CLR Memory(w3wp*)\% Time in GC and heap/LOH counters available on the installed runtime
- HTTP Service Request Queues(*) counters where available
- SQL client/dependency telemetry and network metrics where available

Record machine, app pool, PID, counter path, sampling interval, and timezone. Ensure `w3wp` instances are mapped to app pools/PIDs; instance names can change after recycle.

## Windows events and application telemetry
- Export System and Application events around the same period.
- Include WAS, W3SVC, IIS, ASP.NET, .NET Runtime, and relevant application providers.
- Export structured application logs and APM traces with correlation IDs.
- Include dependency durations and SQL command timings where permitted.

## Operational context
- App pool settings: idle timeout, periodic recycle schedule, private memory limit, rapid-fail protection, queue length, start mode.
- IIS version, Windows version, .NET Framework version, bitness, hosting mode.
- VM/physical sizing, CPU count, memory, storage, network, autoscale/load-balancer configuration.
- Deployment/restart history, backup jobs, scheduled reports, batch jobs, known incidents.
- SQL Server sizing, waits/blocking/deadlocks, connection pool settings, query plans, and database size/growth.

## Sampling and interpretation
- Capture a representative period and retain peak periods.
- Align clocks and timezones across IIS, PerfMon, application logs, events, and database telemetry.
- Keep raw exports immutable; analyze copies.
- Document missing counters and collection gaps.
- Establish business SLOs before defining pass/fail modernization thresholds.
