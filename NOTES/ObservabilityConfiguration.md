# Observability Configuration Guide

## Architecture summary

```
Core.API.Clean.AdditionalService
  ├── Core.Aspire.OpenTelemetry.ServiceDefaults  (OpenTelemetry SDK: traces + metrics)
  └── Serilog pipeline                            (logs: Console + File + optional OTLP)

Core.Aspire.Serilog.ObservabilityService          (AppHost: local dev orchestration + Dashboard)
```

Traces and metrics are exported via OpenTelemetry SDK (OTLP).  
Logs are exported via `Serilog.Sinks.OpenTelemetry` (single OTLP log path, conditional).  
Both paths share the same `OTEL_EXPORTER_OTLP_ENDPOINT`.

---

## Running locally with Aspire Dashboard

```bash
cd Core.Aspire.Serilog.ObservabilityService
dotnet run
```

Aspire starts the API and the Aspire Dashboard. The dashboard URL is printed in the
AppHost console output (default: http://localhost:15888).

The API itself starts on http://localhost:6101 (from appsettings.Development.json).

Aspire automatically injects the following environment variables into the API process:
- `OTEL_EXPORTER_OTLP_ENDPOINT`  → Aspire Dashboard OTLP receiver
- `OTEL_SERVICE_NAME`            → derived from the resource name in AppHost.cs
- `OTEL_RESOURCE_ATTRIBUTES`     → Aspire-supplied resource attributes

Traces, metrics, and logs (via Serilog OTLP sink) all flow to the Dashboard.

---

## Running the API directly (without AppHost)

```bash
cd CoreAPICleanAdditionalService
dotnet run
```

No OTLP endpoint is configured, so the API runs in local-only mode:
- Console and File Serilog sinks remain active.
- OpenTelemetry SDK is initialised but no exporter is attached (safe, no blocking).
- API is fully functional at http://localhost:6101.

---

## Production IIS deployment

Supply these environment variables through IIS application pool environment variables,
`web.config` `<environmentVariables>`, or the deployment pipeline. Do NOT commit them.

| Variable | Description | Example |
|---|---|---|
| `OTEL_EXPORTER_OTLP_ENDPOINT` | OTLP collector or backend URL | `https://otel-collector.example.com:4317` |
| `OTEL_EXPORTER_OTLP_PROTOCOL` | `grpc` (default) or `http/protobuf` | `grpc` |
| `OTEL_SERVICE_NAME` | Service identity in traces/logs | `CoreAPICleanAdditionalService` |
| `OTEL_SERVICE_VERSION` | Service version | `1.0.0` |
| `OTEL_RESOURCE_ATTRIBUTES` | Additional resource tags (key=value,key=value) | `service.namespace=myorg` |
| `OTEL_RESOURCE_ATTRIBUTES_DEPLOYMENT_ENV` | Overrides `deployment.environment.name` | `production` |

When `OTEL_EXPORTER_OTLP_ENDPOINT` is absent:
- No OTLP export occurs for traces or metrics.
- The Serilog OTLP sink is not added; Console and File sinks remain.
- The API starts and operates normally.

---

## Telemetry signal routing

| Signal | Path | Conditional |
|---|---|---|
| Traces | OpenTelemetry SDK → OTLP | Yes — `OTEL_EXPORTER_OTLP_ENDPOINT` required |
| Metrics | OpenTelemetry SDK → OTLP | Yes — `OTEL_EXPORTER_OTLP_ENDPOINT` required |
| Logs | Serilog → Console + File always; Serilog → OTLP sink when endpoint configured | Partial |

---

## Duplicate prevention

- `builder.Logging.AddOpenTelemetry()` is NOT called in ServiceDefaults.  
  Serilog is the sole log provider; adding the OTel ILogger provider would create
  duplicate log events at the OTLP endpoint.
- `OpenTelemetry.Instrumentation.SqlClient` is NOT added.  
  The database provider is SQLite (`Microsoft.EntityFrameworkCore.Sqlite`), not
  `Microsoft.Data.SqlClient`. SqlClient instrumentation has no effect here.
  SQL query activity is already visible through Serilog at Information level
  via the `Microsoft.EntityFrameworkCore.Database.Command` override.

---

## Health endpoints

| Path | Purpose | Environment |
|---|---|---|
| `/health` | All registered health checks (readiness) | Development only |
| `/alive` | Liveness only (`live`-tagged checks) | Development only |

The `self` liveness check does not probe the database or any remote dependency.

To expose health endpoints in production, modify `MapDefaultEndpoints()` in
`Core.Aspire.OpenTelemetry.ServiceDefaults/Extensions.cs` and secure the endpoints
with appropriate authentication/IP restrictions before enabling.

---

## Sampling

The current configuration uses the default SDK sampler (sample everything).
For production, tail-based sampling is best handled at the collector level
(e.g. OpenTelemetry Collector, Grafana Tempo, etc.) rather than in the application.
If head-based sampling is required, add `.SetSampler(new TraceIdRatioBasedSampler(0.1))`
in `Extensions.cs` `WithTracing(...)` and document the ratio in environment config.

---

## Troubleshooting

**No traces in dashboard**  
Verify `OTEL_EXPORTER_OTLP_ENDPOINT` is set and the endpoint is reachable.
Check the API startup logs for OTel exporter connection errors (they are logged
at Warning and do not fail the application).

**Duplicate log events in OTLP backend**  
Confirm `builder.Logging.AddOpenTelemetry()` is not present in Extensions.cs.
Only `Serilog.Sinks.OpenTelemetry` should write to OTLP.

**TraceId / SpanId missing in log files**  
These are populated from the active `Activity`. They appear on log events that
occur within an active ASP.NET Core request trace. Static startup logs will show
empty values — this is expected.

**API fails to start with exporter unavailable**  
The OTel SDK and Serilog OTLP sink both use asynchronous, non-blocking export.
An unreachable endpoint produces export errors in background telemetry but does
not throw in the request path. If startup is failing, check for a misconfigured
endpoint format (e.g. missing scheme or wrong port).
