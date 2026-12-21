
# Technical Standards

## Target Framework

All new .NET projects must target net10.0.

## Architecture

Use the existing ASP.NET Core MVC application
as the primary application.

Introduce the following supporting projects:

1. ServiceDefaults
2. AppHost

### ServiceDefaults

Responsibilities:

- Configure OpenTelemetry.
- Configure distributed tracing.
- Configure application metrics.
- Configure OTLP exporters.
- Register ASP.NET Core instrumentation.
- Register HttpClient instrumentation.
- Register .NET runtime instrumentation.
- Register Kestrel metrics.

Keep this project focused on shared
observability configuration.

### AppHost

Responsibilities:

- Orchestrate the existing MVC application.
- Start the Aspire Dashboard.
- Configure the local OTLP integration.
- Provide application resource identification.
- Support local development and diagnostics.

## OpenTelemetry Standards

Use the official OpenTelemetry .NET SDK
and compatible instrumentation packages.

Required instrumentation:

- OpenTelemetry.Instrumentation.AspNetCore
- OpenTelemetry.Instrumentation.Http
- OpenTelemetry.Instrumentation.Runtime
- OpenTelemetry.Exporter.OpenTelemetryProtocol

Use compatible stable package versions
for .NET 10 and the selected Aspire SDK.

Do not use deprecated packages or APIs.

## Distributed Tracing

Capture:

- Incoming HTTP requests.
- Outgoing HttpClient requests.
- HTTP status codes.
- Request duration.
- Trace ID.
- Span ID.
- Parent-child span relationships.

Ensure trace context propagation across
supported HTTP API calls.

Do not capture sensitive HTTP headers,
request bodies, access tokens or personal data.

## Metrics

Capture:

- ASP.NET Core request metrics.
- HTTP client metrics.
- Kestrel server metrics.
- .NET runtime metrics.
- Process-related metrics where supported.

Avoid high-cardinality metric labels.

## Logging

Serilog is the existing logging framework.

Preserve:

- Existing Serilog configuration.
- Existing sinks.
- Existing logging levels.
- Existing application logging behavior.

Integrate Serilog events with the OTLP
pipeline without exporting duplicate logs.

Use trace and span correlation identifiers
where supported.

Inspect the current Serilog configuration
before selecting the integration approach.

Prefer Serilog.Sinks.OpenTelemetry when
Serilog is the active logging pipeline.

Do not replace Serilog with another logger.

## Hosting

Continue using Kestrel.

Do not introduce IIS hosting requirements.

Do not change existing hosting configuration.

## Testing and Validation

No unit-testing framework is currently used.

Do not introduce unit tests.

Use the following validation:

- dotnet restore
- dotnet build
- Local application startup
- Aspire Dashboard verification
- HTTP request smoke testing
- Outgoing API call verification
- Telemetry verification
