# Requirements: Add .NET Aspire and OpenTelemetry to Existing .NET 10 API

## 1. Objective
Add .NET Aspire and OpenTelemetry to the existing .NET 10 ASP.NET Core Web API while preserving existing Serilog logging, EF Core/SQL Server behavior, API contracts, and IIS deployment compatibility.

## 2. User stories and acceptance criteria

### REQ-01: Repository discovery and baseline
As a maintainer, I want the implementation to inspect the existing solution before changing it so that the integration follows established conventions.

Acceptance criteria:
- The solution, API project, target framework, package management, Serilog setup, sinks, EF Core registration, health checks, and tests are documented in the design/implementation notes.
- Existing build and test commands are recorded.
- No project is renamed or moved without explicit approval.
- A baseline build and existing tests pass before implementation, or pre-existing failures are recorded separately.

### REQ-02: Shared ServiceDefaults project
As a developer, I want reusable Aspire ServiceDefaults so that telemetry configuration is consistent and not duplicated in the API.

Acceptance criteria:
- A ServiceDefaults project compatible with .NET 10 is added using the supported Aspire template or equivalent generated structure.
- The API references ServiceDefaults.
- The API calls `AddServiceDefaults()` during host construction.
- Default health endpoints are mapped using `MapDefaultEndpoints()` only where appropriate; follow the generated template's development exposure policy and existing health-check conventions.
- ServiceDefaults contains no domain or business logic.

### REQ-03: Distributed tracing
As an operator, I want request and dependency traces so that I can follow a request through the API and its dependencies.

Acceptance criteria:
- ASP.NET Core inbound request instrumentation is enabled.
- Trace context is propagated using W3C Trace Context where supported.
- SQL dependency spans are enabled using one authoritative instrumentation path.
- Trace resource metadata includes stable service name, service namespace (if known), and deployment/environment attributes.
- Sensitive data and high-cardinality identifiers are not added as span attributes.
- Sampling is configurable and documented.

### REQ-04: Metrics
As an operator, I want service and runtime metrics so that I can observe performance and resource behavior.

Acceptance criteria:
- ASP.NET Core request metrics, and .NET runtime metrics are collected using maintained OpenTelemetry instrumentation.
- Metrics include useful duration/count/error measurements where supported by standard instruments.
- Metric dimensions are bounded and low-cardinality.
- No user-specific IDs, raw query strings, SQL text, or exception messages are metric labels.
- Export interval and exporter configuration are configurable where supported.

### REQ-05: Serilog preservation and log correlation
As a developer, I want to retain Serilog while correlating logs with traces.

Acceptance criteria:
- Existing Serilog configuration, sinks, enrichers, filters, minimum levels, and retention policies are preserved.
- Log events include trace/span correlation identifiers when an Activity is active, using supported Serilog/OpenTelemetry correlation mechanisms.
- Exactly one intentional OTLP export route is configured for a given log event.
- If a Serilog OTLP sink is selected, it is conditional on exporter configuration and does not replace existing sinks.
- Exporter outages do not cause application startup failure or request failure.
- No secrets, authorization data, cookies, request bodies, or SQL parameter values are logged/exported.

### REQ-06: SQL Server / EF Core observability
As an operator, I want SQL dependency timing and failures visible without duplicate spans or unsafe data capture.

Acceptance criteria:
- Existing SQL Server and EF Core registration remain unchanged except for telemetry integration.
- SQL dependency spans capture duration, success/failure, and safe dependency metadata.
- SQL command text and parameter values are disabled by default.
- EF Core interceptors, if already present, are reviewed to prevent duplicate measurements/spans.
- Connection pool and database metrics are included only where supported by the selected instrumentation and verified in tests; do not invent metrics.

### REQ-07: Aspire AppHost and local dashboard
As a developer, I want to run the existing API through Aspire locally and inspect telemetry in the dashboard.

Acceptance criteria:
- An AppHost project is added and references the existing API using the repository's actual project path.
- Running AppHost starts the API and Aspire Dashboard in local development.
- The dashboard receives OTLP traces, metrics, and configured logs.
- The API remains runnable directly without AppHost.
- AppHost does not contain production secrets or require production deployment.

### REQ-08: Environment-specific configuration
As an operator, I want telemetry destinations and behavior to be configurable per environment.

Acceptance criteria:
- Local Aspire orchestration configures the OTLP endpoint through Aspire-provided environment configuration.
- Production export is configurable using standard OTLP environment variables or equivalent configuration.
- No exporter endpoint or credential is hard-coded.
- When no exporter endpoint is configured, the API follows the documented safe behavior and continues to operate.
- Development and production configuration are separated.

### REQ-09: Health checks
As an operator, I want liveness and readiness signals without exposing sensitive information.

Acceptance criteria:
- `/health` and `/alive` behavior is reviewed against existing health endpoints.
- No duplicate routes are introduced.
- Liveness does not depend on remote database availability.
- Readiness/dependency checks follow existing operational policy.
- Health endpoints are not exposed publicly in production unless explicitly authorized.

### REQ-10: Compatibility and non-regression
As a maintainer, I want the observability change to avoid application behavior changes.

Acceptance criteria:
- Existing API routes, response contracts, authentication, authorization, database operations, and business rules remain unchanged.
- API runs under the existing IIS deployment model.
- AppHost is not required in production.
- Build, automated tests, and smoke tests pass.
- Telemetry disabled/unavailable scenarios are tested.
- Documentation explains local execution, environment configuration, dashboard use, and production exporter setup.

## 3. Non-functional requirements
- Minimal overhead: avoid excessive sampling, expensive enrichment, synchronous network export, and unbounded dimensions.
- Resilience: telemetry exporter failures must not take down business request processing.
- Security: follow data minimization and least privilege.
- Maintainability: centralize shared telemetry defaults in ServiceDefaults.
- Compatibility: use packages compatible with .NET 10 and the selected Aspire SDK.
- Operability: document service identity, environment tagging, sampling, exporter configuration, and health endpoint exposure.

## 4. Out of scope
- Replacing Serilog.
- Replatforming IIS or changing production hosting.
- Replacing SQL Server or EF Core.
- Adding business-specific metrics without a separately reviewed metric catalogue.
- Introducing a production collector/backend as part of this change unless explicitly approved.
