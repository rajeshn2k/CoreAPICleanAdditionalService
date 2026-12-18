# Technical Steering

## Required platform
- Target framework: `net10.0`.
- Existing ASP.NET Core Web API.
- Existing Serilog configuration and hosting integration.
- Existing Entity Framework Core and SQL Server provider.
- .NET Aspire AppHost and ServiceDefaults compatible with .NET 10.
- OpenTelemetry .NET SDK and maintained instrumentation packages compatible with the selected Aspire release.

## Architecture rules
1. Inspect the repository and existing package versions before editing. Do not assume project names, namespaces, package versions, Serilog sinks, or hosting model.
2. Use Aspire ServiceDefaults as the shared location for service telemetry defaults.
3. Use Aspire AppHost for local orchestration and dashboard integration. Do not make AppHost a production runtime dependency.
4. Preserve Serilog as the application's logging framework.
5. Configure one intentional log export path. Do not enable both a Serilog OTLP sink and an OpenTelemetry ILogger provider for the same events unless filtering/routing explicitly prevents duplicates.
6. Configure tracing and metrics with OpenTelemetry. Use OTLP export when an endpoint is configured.
7. Instrument ASP.NET Core inbound requests, and .NET runtime metrics.
8. Instrument SQL dependencies using a single authoritative source. Prefer Microsoft.Data.SqlClient OpenTelemetry instrumentation for SQL client dependency spans; do not also create equivalent EF Core command spans unless there is a documented reason and distinct semantic purpose.
9. Keep telemetry configuration environment-driven. Never hard-code exporter endpoints, API keys, or credentials.
10. Do not capture SQL parameter values, full SQL statements by default, request/response bodies, authorization headers, cookies, or secrets.
11. Use low-cardinality metric dimensions. Never use user IDs, order IDs, raw URLs, exception messages, or SQL text as metric labels.
12. Health endpoints must not expose sensitive environment or dependency details.
13. Avoid changing existing retry, timeout, connection-pool, database, authentication, authorization, or business behavior as part of this observability feature.
14. Use package versions compatible with .NET 10 and the chosen Aspire SDK. Inspect the current repository's package management conventions and central package management before adding references.

## Serilog and OpenTelemetry
- Retain current Serilog sinks and enrichers.
- Correlate logs with `TraceId` and `SpanId` where available.
- Add OTLP log export through the existing Serilog pipeline only when configured and approved.
- Ensure exporter failures do not prevent API startup or request processing.
- Do not silently remove console/file sinks or alter retention behavior.

## Production hosting
The API currently has an IIS hosting context. Preserve IIS compatibility. AppHost is for local development orchestration unless the repository explicitly documents another deployment target. Production OTLP export must be independently configurable through environment variables or application configuration.
