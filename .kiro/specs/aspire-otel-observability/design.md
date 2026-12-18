# Design: Aspire and OpenTelemetry Integration

## 1. Design summary
Integrate Aspire incrementally into the existing .NET 10 API. Add an Aspire AppHost for local orchestration and dashboard discovery, plus a ServiceDefaults project for shared telemetry configuration. The API continues to own application behavior and Serilog configuration.

The production API remains independently deployable to IIS. AppHost is not deployed to IIS.

## 2. Proposed solution topology

```mermaid
flowchart TB
    Dev[Developer] --> Host[Aspire AppHost]
    Host --> API[Existing .NET 10 Web API]
    Host --> Dash[Aspire Dashboard]
    API --> SD[ServiceDefaults]
    API --> Serilog[Existing Serilog pipeline]
    API --> OTel[OpenTelemetry SDK]
    Serilog --> OTLP[OTLP endpoint]
    OTel --> OTLP
    OTLP --> Dash
    OTLP --> Backend[Optional production OTLP backend]
    API --> EF[Existing EF Core]
    EF --> SQL[(SQL Server)]
```

AppHost configures the local API resource and Aspire supplies local OTLP endpoint configuration. ServiceDefaults configures telemetry inside the API process. The dashboard is a local visualization tool, not the instrumentation library.

## 3. Project responsibilities

### Existing API
- Retain controllers, middleware, DI registrations, EF Core and Serilog.
- Reference ServiceDefaults.
- Call `builder.AddServiceDefaults()` before `builder.Build()`.
- Map default endpoints only after checking existing health route behavior and environment policy.
- Keep telemetry-specific application configuration environment-driven.

### ServiceDefaults
- Provide shared OpenTelemetry resource identity.
- Configure ASP.NET Core and .NET runtime instrumentation.
- Configure SQL Client instrumentation once, subject to package/API compatibility and review of existing EF Core interceptors.
- Configure OTLP exporters using supported Aspire defaults and environment variables.
- Provide health checks and service discovery only where appropriate.
- Do not contain business code.

### AppHost
- Reference the existing API project.
- Add the API as a local project resource.
- Allow Aspire to provide OTLP endpoint and dashboard wiring.
- Do not duplicate telemetry SDK setup in AppHost.
- Do not include production credentials.

## 4. Startup integration

Expected conceptual API startup (adapt to existing Program.cs; do not blindly replace it):

```csharp
var builder = WebApplication.CreateBuilder(args);

// Preserve existing Serilog bootstrap and configuration.
// Preserve existing service registrations.

builder.AddServiceDefaults();

// Existing registrations continue here.

var app = builder.Build();

// Preserve existing middleware order.
// Preserve existing endpoint mappings.

// Map only if not already provided by the application.
app.MapDefaultEndpoints();

app.Run();
```

The implementation must inspect the generated ServiceDefaults template because template APIs and defaults can evolve. Avoid copying obsolete Aspire examples.

## 5. Telemetry pipeline

### Traces
- ASP.NET Core instrumentation: inbound HTTP server activities.
- HttpClient instrumentation: outbound HTTP client activities.
- SQL Client instrumentation: SQL dependency activities, one authoritative path.
- W3C trace context propagation.
- Resource attributes: `service.name`, `service.namespace` when known, `service.version` where available, and `deployment.environment.name`.
- Sampling: configurable; use a conservative production default and document tail-based sampling as a collector/backend concern rather than implementing it inside the API.

### Metrics
- ASP.NET Core request metrics.
- .NET runtime metrics.
- Add custom business metrics only through a separate reviewed requirement.
- Keep labels low-cardinality. Never label by user ID, order ID, request path containing identifiers, SQL statement, exception text, or arbitrary query values.

### Logs and Serilog
- Keep the existing Serilog host integration and sinks.
- Ensure trace/span correlation is available in structured log events.
- Choose exactly one OTLP log route:
  A. Serilog OTLP sink, conditionally enabled; or
  B. OpenTelemetry logging provider, only if Serilog is not independently exporting the same events.
- Inspect current Serilog packages and configuration before selecting the implementation.
- Do not call `ClearProviders()` or replace Serilog without a demonstrated need.
- Use bounded buffering and non-blocking export behavior supported by the selected sink/provider.
- Verify that the Aspire Dashboard receives logs in the chosen configuration.

## 6. SQL Server instrumentation and duplicate prevention
Use one primary source for SQL dependency spans, preferably `OpenTelemetry.Instrumentation.SqlClient` for `Microsoft.Data.SqlClient` operations where compatible with the application's provider/version.

Review:
- Existing EF Core interceptors.
- Any custom diagnostic listeners.
- Any existing Application Insights SQL dependency instrumentation.
- Existing SQL logging.

Do not enable multiple instrumentations that create duplicate spans for one SQL operation. If EF interceptors are retained for custom measurements, distinguish those measurements from dependency spans and avoid duplicate recording. Disable statement/parameter capture by default.

## 7. Configuration

Use environment variables and configuration binding; do not hard-code endpoints.

Relevant standard OpenTelemetry environment variables may include:
- `OTEL_SERVICE_NAME`
- `OTEL_RESOURCE_ATTRIBUTES`
- `OTEL_EXPORTER_OTLP_ENDPOINT`
- `OTEL_EXPORTER_OTLP_PROTOCOL`
- Signal-specific OTLP endpoint variables if required by the selected exporter.

Aspire AppHost should inject local endpoint configuration. Production IIS configuration should independently supply the production collector/backend endpoint and credentials through the approved secret/configuration mechanism.

Do not assume the same OTLP protocol or endpoint path for every backend; verify the chosen exporter and destination requirements.

## 8. Health checks
- Inspect current health routes before mapping Aspire defaults.
- Keep liveness separate from dependency readiness.
- Do not make liveness depend on SQL Server.
- Do not expose detailed health output, connection strings, or exception details to unauthenticated public callers.
- Follow the generated ServiceDefaults template's development endpoint policy; explicitly configure production access.

## 9. Security and privacy
- No credentials, tokens, cookies, authorization headers, request bodies, response bodies, or SQL parameter values in telemetry.
- Avoid full SQL text capture.
- Sanitize exception and URL attributes where they may contain sensitive data.
- Use TLS and authentication for remote OTLP endpoints as required by the selected backend.
- Do not commit secrets in AppHost, appsettings, launch profiles, or repository files.

## 10. Failure behavior and performance
- Telemetry export must be asynchronous/batched as supported by the selected libraries.
- Exporter unavailability must not fail API requests or block application startup by default.
- Configure bounded queues/batches and shutdown flush timeout according to package capabilities.
- Use sampling and avoid expensive custom enrichers.
- Validate overhead with a representative load test; record baseline and post-change CPU, memory, request latency, and export behavior.

## 11. Testing strategy
- Unit/integration test service registration where practical.
- Verify a test HTTP request produces a server trace.
- Verify SQL dependency telemetry with a test database or controlled integration test.
- Verify trace/span IDs appear in Serilog events.
- Verify OTLP logs are not duplicated.
- Verify metrics are emitted with bounded dimensions.
- Verify API starts with exporter disabled and with exporter unavailable.
- Verify existing health routes do not conflict.
- Run existing test suite and API smoke tests.
- Validate direct API execution and IIS-compatible publish output.
- Validate local AppHost dashboard visibility.

## 12. Decisions requiring repository inspection
Before implementation, Kiro must report:
1. Existing Serilog packages, sinks, enrichers, and bootstrap order.
2. Existing Application Insights or other telemetry SDKs, if any.
3. Existing EF Core interceptors and SQL instrumentation.
4. Existing health endpoints and middleware order.
5. Current project names and solution organization.
6. Aspire SDK/template version available with installed .NET 10 SDK.
7. Chosen log OTLP export strategy and rationale.
8. Chosen SQL instrumentation and duplicate prevention plan.

If any decision cannot be established from the repository, ask the developer rather than guessing.
