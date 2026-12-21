
# Feature: Add Aspire and OpenTelemetry to Existing MVC Application

## 1. Overview

Introduce .NET Aspire and OpenTelemetry into
an existing ASP.NET Core MVC application
targeting .NET 10.

The application currently uses:

- ASP.NET Core MVC
- Kestrel
- HttpClient
- Serilog

The enhancement must preserve the existing
application architecture and functionality.

## 2. User Stories and Requirements

### Requirement 1: Existing Application Compatibility

WHEN OpenTelemetry is introduced,
THE SYSTEM SHALL preserve the existing
ASP.NET Core MVC architecture.

WHEN the application starts,
THE SYSTEM SHALL continue using Kestrel.

THE SYSTEM SHALL preserve all existing
MVC routes, controllers, views and services.

### Requirement 2: Aspire Integration

WHEN the solution is executed through
the Aspire AppHost,
THE SYSTEM SHALL start the existing
MVC application.

THE SYSTEM SHALL make the Aspire Dashboard
available for local development.

THE SYSTEM SHALL configure the application
to export telemetry using OTLP.

### Requirement 3: Distributed Tracing

WHEN a browser sends an HTTP request
to the MVC application,
THE SYSTEM SHALL generate an HTTP
server activity.

WHEN an MVC controller or service makes
an outgoing HttpClient API request,
THE SYSTEM SHALL capture the outgoing
HTTP client activity.

THE SYSTEM SHALL preserve trace context
propagation when supported by the
downstream API.

THE SYSTEM SHALL correlate incoming
and outgoing activities using trace IDs.

THE SYSTEM SHALL capture:

- HTTP method
- Request route or safe URL representation
- Response status
- Request duration
- Trace ID
- Span ID

THE SYSTEM SHALL NOT capture credentials,
access tokens or sensitive request payloads.

### Requirement 4: Application Metrics

THE SYSTEM SHALL collect ASP.NET Core
request metrics.

THE SYSTEM SHALL collect HttpClient metrics.

THE SYSTEM SHALL collect .NET runtime metrics.

THE SYSTEM SHALL collect Kestrel metrics
where available.

Metrics SHALL include appropriate
measurements for:

- Request duration
- Request count
- HTTP response status
- Active requests
- Outgoing HTTP request duration
- Runtime memory
- Garbage collection
- Thread-pool behavior

Avoid introducing high-cardinality labels.

### Requirement 5: Serilog Integration

THE SYSTEM SHALL retain Serilog as
the existing logging framework.

THE SYSTEM SHALL preserve existing
logging destinations and configuration.

THE SYSTEM SHALL support exporting
structured Serilog events through OTLP.

THE SYSTEM SHALL correlate logs with
distributed traces using trace and
span identifiers where available.

THE SYSTEM SHALL prevent duplicate
log exports.

### Requirement 6: Service Defaults

THE SYSTEM SHALL introduce a
ServiceDefaults project.

The project SHALL centralize reusable
OpenTelemetry configuration.

The project SHALL expose a clear
registration method for the MVC application.

Telemetry-only registration SHALL NOT
silently introduce unrelated changes
to HttpClient behavior or application
health endpoint behavior.

### Requirement 7: Aspire AppHost

THE SYSTEM SHALL introduce an
Aspire AppHost project.

THE AppHost SHALL reference the existing
MVC application.

THE AppHost SHALL configure the MVC
application as an Aspire resource.

THE AppHost SHALL enable local
development observability.

### Requirement 8: Configuration

THE SYSTEM SHALL support environment-based
OpenTelemetry configuration.

THE SYSTEM SHALL support:

- OTEL_SERVICE_NAME
- OTEL_RESOURCE_ATTRIBUTES
- OTEL_EXPORTER_OTLP_ENDPOINT
- OTEL_EXPORTER_OTLP_PROTOCOL
- OTEL_EXPORTER_OTLP_HEADERS, when required

Secrets SHALL NOT be committed to source control.

### Requirement 9: Performance and Scalability

THE SYSTEM SHALL use asynchronous,
non-blocking telemetry export mechanisms.

THE SYSTEM SHALL avoid unnecessary
synchronous logging or telemetry operations.

THE SYSTEM SHALL support configurable
sampling and batching.

Production configuration SHALL NOT
automatically use AlwaysOn sampling.

### Requirement 10: Validation

THE SYSTEM SHALL compile successfully
under .NET 10.

THE SYSTEM SHALL start through the
Aspire AppHost.

THE SYSTEM SHALL display application
traces, metrics and logs in the
Aspire Dashboard.

THE SYSTEM SHALL demonstrate tracing
for an incoming MVC request and
outgoing HttpClient request.

No unit-testing framework or unit tests
shall be introduced.

Validation SHALL use build verification,
manual smoke testing and dashboard inspection.

## 3. Out of Scope

- Rewriting the MVC application.
- Replacing Serilog.
- Replacing Kestrel.
- Changing business logic.
- Introducing a database.
- Introducing unit-testing projects.
- Introducing Kubernetes deployment.
- Introducing production monitoring infrastructure.
- Changing external API contracts.

## 4. Acceptance Criteria

AC-01: Existing application builds successfully.

AC-02: Existing MVC functionality remains operational.

AC-03: Aspire AppHost starts the MVC application.

AC-04: Aspire Dashboard is accessible.

AC-05: Incoming HTTP requests generate traces.

AC-06: Outgoing HttpClient calls generate traces.

AC-07: Trace IDs correlate related activities.

AC-08: ASP.NET Core metrics are available.

AC-09: HttpClient metrics are available.

AC-10: Runtime metrics are available.

AC-11: Kestrel metrics are available where supported.

AC-12: Existing Serilog logging continues working.

AC-13: Logs can be visualized through OTLP.

AC-14: Duplicate log exports are avoided.

AC-15: No unit-testing framework is introduced.

AC-16: No sensitive data is exported.

AC-17: Production and development telemetry
       configurations are independently configurable.
