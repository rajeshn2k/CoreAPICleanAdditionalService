
# Implementation Tasks

## Phase 1: Existing Application Assessment

- [ ] 1.1 Inspect the complete solution structure.
- [ ] 1.2 Identify the MVC project and its target framework.
- [ ] 1.3 Inspect existing Program.cs.
- [ ] 1.4 Inspect existing Serilog configuration.
- [ ] 1.5 Identify existing HttpClient registrations.
- [ ] 1.6 Inspect existing middleware configuration.
- [ ] 1.7 Identify existing hosting and Kestrel settings.
- [ ] 1.8 Record existing NuGet dependencies.
- [ ] 1.9 Identify potential package conflicts.
- [ ] 1.10 Document baseline application behavior.

Deliverable:
Existing application assessment.

## Phase 2: ServiceDefaults Implementation

- [ ] 2.1 Create ServiceDefaults project.
- [ ] 2.2 Target net10.0.
- [ ] 2.3 Add compatible OpenTelemetry dependencies.
- [ ] 2.4 Implement resource configuration.
- [ ] 2.5 Implement ASP.NET Core tracing.
- [ ] 2.6 Implement HttpClient tracing.
- [ ] 2.7 Implement ASP.NET Core metrics.
- [ ] 2.8 Implement HttpClient metrics.
- [ ] 2.9 Implement runtime metrics.
- [ ] 2.10 Register Kestrel metrics.
- [ ] 2.11 Implement OTLP exporter configuration.
- [ ] 2.12 Implement environment-based configuration.
- [ ] 2.13 Ensure telemetry registration is idempotent.

Deliverable:
Reusable ServiceDefaults project.

## Phase 3: Existing MVC Integration

- [ ] 3.1 Add ServiceDefaults project reference.
- [ ] 3.2 Inspect existing Program.cs.
- [ ] 3.3 Register OpenTelemetry before Build().
- [ ] 3.4 Preserve existing Serilog initialization.
- [ ] 3.5 Preserve existing HttpClient registrations.
- [ ] 3.6 Verify outgoing HTTP instrumentation.
- [ ] 3.7 Verify incoming HTTP instrumentation.
- [ ] 3.8 Verify trace propagation.
- [ ] 3.9 Ensure independent Kestrel execution works.

Deliverable:
Instrumented existing MVC application.

## Phase 4: Serilog Integration

- [ ] 4.1 Inspect existing Serilog sinks.
- [ ] 4.2 Inspect existing logging configuration.
- [ ] 4.3 Select compatible Serilog OTLP integration.
- [ ] 4.4 Configure OTLP log export.
- [ ] 4.5 Configure trace and span correlation.
- [ ] 4.6 Preserve existing logging destinations.
- [ ] 4.7 Prevent duplicate log exports.
- [ ] 4.8 Verify structured log properties.
- [ ] 4.9 Review sensitive data filtering.

Deliverable:
Serilog and OpenTelemetry integration.

## Phase 5: Aspire AppHost

- [ ] 5.1 Create Aspire AppHost project.
- [ ] 5.2 Target the supported .NET 10 Aspire SDK.
- [ ] 5.3 Add reference to existing MVC project.
- [ ] 5.4 Register MVC application as a resource.
- [ ] 5.5 Configure local Aspire orchestration.
- [ ] 5.6 Configure dashboard integration.
- [ ] 5.7 Verify OTLP environment configuration.
- [ ] 5.8 Preserve existing Kestrel configuration.

Deliverable:
Working Aspire AppHost.

## Phase 6: Build and Runtime Validation

- [ ] 6.1 Execute dotnet restore.
- [ ] 6.2 Execute dotnet build.
- [ ] 6.3 Fix compilation issues.
- [ ] 6.4 Start MVC application independently.
- [ ] 6.5 Verify existing MVC routes.
- [ ] 6.6 Start application using Aspire AppHost.
- [ ] 6.7 Access Aspire Dashboard.
- [ ] 6.8 Execute an incoming MVC request.
- [ ] 6.9 Trigger an outgoing HttpClient API call.
- [ ] 6.10 Verify distributed trace visualization.
- [ ] 6.11 Verify metrics visualization.
- [ ] 6.12 Verify Serilog log visualization.
- [ ] 6.13 Verify trace and log correlation.
- [ ] 6.14 Verify existing Serilog sinks.
- [ ] 6.15 Verify no sensitive telemetry data.
- [ ] 6.16 Verify no duplicate telemetry.
- [ ] 6.17 Verify independent application startup.

Deliverable:
Validated Aspire and OpenTelemetry implementation.

## Phase 7: Documentation

- [ ] 7.1 Document solution architecture.
- [ ] 7.2 Document project dependencies.
- [ ] 7.3 Document local startup procedure.
- [ ] 7.4 Document Aspire Dashboard access.
- [ ] 7.5 Document telemetry configuration.
- [ ] 7.6 Document Serilog integration.
- [ ] 7.7 Document production OTLP configuration.
- [ ] 7.8 Document troubleshooting procedures.

Deliverable:
Implementation and operational documentation.

## Restrictions

- Do not introduce unit tests.
- Do not modify business logic.
- Do not replace Serilog.
- Do not replace Kestrel.
- Do not introduce unnecessary dependencies.
- Do not overwrite existing configurations.
- Do not consider the implementation complete
  without dashboard verification.
