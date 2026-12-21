
# Technical Design: Aspire and OpenTelemetry Integration

## 1. Architecture Overview

Enhance the existing ASP.NET Core MVC application
using .NET Aspire and OpenTelemetry.

Target framework: .NET 10.

Introduce:

1. Application.ServiceDefaults
2. Application.AppHost

Retain the existing MVC project.

The MVC application remains independently
executable without Aspire orchestration.

## 2. Project Responsibilities

### 2.1 Existing MVC Application

Responsibilities:

- Handle incoming browser requests.
- Execute MVC controllers and services.
- Make external API calls through HttpClient.
- Continue existing Serilog logging.
- Generate OpenTelemetry traces and metrics.
- Export telemetry through OTLP.

### 2.2 ServiceDefaults

Responsibilities:

- Configure OpenTelemetry SDK.
- Register ASP.NET Core instrumentation.
- Register HttpClient instrumentation.
- Register runtime instrumentation.
- Register Kestrel metrics.
- Configure OTLP exporters.
- Configure resource metadata.

Expose:

ConfigureOpenTelemetry()

This method must configure telemetry only.

Do not introduce unnecessary health checks,
service discovery or HttpClient resilience
changes as a side effect.

### 2.3 AppHost

Responsibilities:

- Register the existing MVC project.
- Start the application.
- Provide Aspire Dashboard integration.
- Configure local development orchestration.

Use the current supported Aspire project
template and SDK.

## 3. NuGet Dependencies

Inspect existing dependencies before adding packages.

ServiceDefaults should use compatible
stable versions of:

- OpenTelemetry.Extensions.Hosting
- OpenTelemetry.Exporter.OpenTelemetryProtocol
- OpenTelemetry.Instrumentation.AspNetCore
- OpenTelemetry.Instrumentation.Http
- OpenTelemetry.Instrumentation.Runtime

Use the Aspire SDK and hosting packages
appropriate for .NET 10.

Use Serilog.Sinks.OpenTelemetry for
Serilog-to-OTLP integration if the
existing Serilog configuration permits it.

Use a compatible Serilog span enrichment
approach for trace correlation.

Do not introduce duplicate OpenTelemetry
SDK registrations or exporters.

Do not hardcode package versions without
checking compatibility.

## 4. OpenTelemetry Configuration

Implement the configuration in:

Application.ServiceDefaults/Extensions.cs

Create a reusable extension method:

public static TBuilder ConfigureOpenTelemetry<TBuilder>(
    this TBuilder builder)
    where TBuilder : IHostApplicationBuilder

Configure the following:

### 4.1 Resource Configuration

Set service resource information:

- Service name
- Service version
- Deployment environment

Use standard OpenTelemetry resource attributes.

Use OTEL_SERVICE_NAME when provided.

Do not use sensitive information in resource
attributes.

### 4.2 Tracing

Register:

- ASP.NET Core instrumentation
- HttpClient instrumentation

Ensure trace propagation works through
outgoing HTTP requests.

Register the appropriate ActivitySource
when custom application activities are added.

Use configurable sampling.

Development may use AlwaysOn sampling
for troubleshooting.

Production must use a configurable
sampling strategy.

Avoid capturing sensitive HTTP headers.

Exclude noisy diagnostic endpoints
from tracing where appropriate.

### 4.3 Metrics

Register:

- ASP.NET Core instrumentation
- HttpClient instrumentation
- Runtime instrumentation

Register relevant meters where required:

- Microsoft.AspNetCore.Hosting
- Microsoft.AspNetCore.Server.Kestrel
- System.Net.Http

Do not register the same instrumentation
or meter multiple times.

Use appropriate metric aggregation and
avoid high-cardinality dimensions.

### 4.4 Exporters

Configure the OTLP exporter.

Read endpoint and protocol from environment
variables and standard OpenTelemetry configuration.

Do not hardcode localhost endpoints.

The application must be able to run
without Aspire when an OTLP endpoint
is not configured.

Do not require an OTLP connection for
normal MVC application startup.

## 5. Program.cs Integration

Inspect the existing Program.cs first.

Integrate telemetry registration after
WebApplication.CreateBuilder and before
builder.Build().

Example:

var builder = WebApplication.CreateBuilder(args);

builder.ConfigureOpenTelemetry();

// Preserve existing MVC, DI, Serilog,
// HttpClient and other registrations.

var app = builder.Build();

// Preserve existing middleware pipeline.

app.Run();

Do not remove or reorder existing middleware
without a technical justification.

Do not replace existing Serilog setup.

## 6. HttpClient Instrumentation

Inspect existing HttpClient registration.

Support instrumentation for:

- IHttpClientFactory
- Typed HttpClient
- Named HttpClient
- Standard injected HttpClient usage

Capture:

- HTTP method
- Request duration
- HTTP response status
- Trace context
- Client activity

Do not introduce a new HttpClient
registration if one already exists.

Do not create new HttpClient instances
for instrumentation purposes.

Preserve existing timeout and retry policies.

## 7. Serilog and OpenTelemetry Integration

Serilog remains the primary logging framework.

Inspect:

- UseSerilog configuration
- Existing console sinks
- Existing file sinks
- Existing enrichers
- Logging levels
- appsettings.json Serilog configuration

Implement OTLP export without changing
existing logging destinations.

Preferred integration:

Serilog -> OpenTelemetry Sink -> OTLP -> Aspire Dashboard

Configure the OTLP sink using environment
configuration.

Ensure:

- Existing sinks continue operating.
- Structured properties are preserved.
- TraceId and SpanId are included where available.
- Logs are exported once.
- Sensitive information is excluded.

Avoid simultaneously exporting the same
Serilog events through both the Serilog
OTLP sink and an OpenTelemetry ILogger
provider.

Do not add another logging framework.

## 8. AppHost Configuration

Create the Aspire AppHost project.

Reference the existing MVC project.

Register the MVC application using
the supported AddProject API.

Assign a meaningful resource name.

Allow the Aspire hosting integration to
provide OTLP configuration to the application.

Do not change the application's Kestrel
hosting model.

Do not hardcode dynamic dashboard or
resource URLs.

Use the Aspire Dashboard for local
development observability.

## 9. Configuration Management

Support standard OpenTelemetry environment
variables.

Required configuration:

OTEL_SERVICE_NAME
OTEL_RESOURCE_ATTRIBUTES
OTEL_EXPORTER_OTLP_ENDPOINT
OTEL_EXPORTER_OTLP_PROTOCOL

Optional:

OTEL_EXPORTER_OTLP_HEADERS

Use environment-specific configuration.

Do not store production credentials
in appsettings.json.

Keep local development configuration
separate from production configuration.

## 10. Security

Never export:

- Authorization headers
- Access tokens
- Cookies
- Passwords
- Request bodies containing personal data
- Sensitive query-string parameters

Review existing Serilog destructuring
and enrichment behavior.

Apply data minimization to all telemetry.

## 11. Performance

Use the OpenTelemetry batch processors
and standard asynchronous exporters.

Avoid expensive custom instrumentation.

Do not introduce synchronous network
calls during HTTP request processing.

Configure sampling appropriately.

Monitor telemetry overhead during
representative workloads.

## 12. Hosting and Deployment

The MVC application must continue to
run independently using Kestrel.

Aspire AppHost is intended for local
development orchestration initially.

The application must also support an
external OTLP collector or compatible
backend in deployed environments.

Do not treat the Aspire Dashboard as
a production monitoring platform.

Do not introduce production-specific
infrastructure in this enhancement.

## 13. Validation Strategy

No unit tests are required or permitted
as part of this enhancement.

Perform the following manual validation:

1. Restore all NuGet dependencies.
2. Build the entire solution.
3. Run the MVC application independently.
4. Run the MVC application through AppHost.
5. Open the Aspire Dashboard.
6. Execute an MVC browser request.
7. Trigger an outgoing HttpClient API request.
8. Verify incoming and outgoing spans.
9. Verify trace correlation.
10. Verify application metrics.
11. Verify runtime and Kestrel metrics.
12. Verify Serilog events appear in the dashboard.
13. Verify existing Serilog sinks continue working.
14. Verify telemetry does not contain sensitive data.

## 14. Definition of Done

The enhancement is complete when:

- Existing MVC application builds.
- Existing MVC functionality is preserved.
- Aspire AppHost starts successfully.
- Dashboard is accessible.
- Traces are visible.
- Metrics are visible.
- Serilog events are visible through OTLP.
- Trace correlation is working.
- No duplicate log exports occur.
- No unit-testing framework is introduced.
- No sensitive data is exported.
- Independent Kestrel hosting continues working.
