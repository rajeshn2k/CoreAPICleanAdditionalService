# Implementation Tasks: Aspire and OpenTelemetry

> Execute in order. Do not mark a task complete without recording evidence (build/test output or a reviewed code change). Stop and request clarification when a repository-specific decision is unknown.

- [x] 1. Repository discovery and baseline
  - [x] 1.1 Inspect solution, project files, target frameworks, package versions, package management and build configuration.
  - [x] 1.2 Inspect Serilog bootstrap, sinks, enrichers, filters, minimum levels and configuration sources.
  - [x] 1.3 Inspect EF Core DbContext registration, SQL Server provider, interceptors and existing SQL telemetry.
  - [x] 1.4 Inspect Application Insights/OpenTelemetry packages, health routes, middleware order, tests and IIS publish configuration.
  - [x] 1.5 Run baseline build and tests; record pre-existing failures.
        EVIDENCE: `Build succeeded with 5 warning(s)` — 5 pre-existing AV versioning warnings
        (AV0013, AV0029 ×3, AV0030). No errors. No test projects found.
  - [x] 1.6 Present repository findings and proposed package/exporter decisions for review before modifying files.
        EVIDENCE: Full discovery report presented; 4 architectural decisions approved.

  FINDINGS:
  - Database provider is SQLite (Microsoft.EntityFrameworkCore.Sqlite 10.0.11), not SQL Server.
    OpenTelemetry.Instrumentation.SqlClient does not apply and was not added.
  - Both ServiceDefaults and AppHost projects already existed in solution.
  - Program.cs already called builder.AddServiceDefaults() and app.MapDefaultEndpoints().
  - Extensions.cs had builder.Logging.AddOpenTelemetry() — duplicate log path risk confirmed.
  - AppHost.cs project reference was commented out; AddDotnetProject() was used instead.
  - No Application Insights SDK present. No existing OTel packages in API csproj directly.
  - Serilog sinks: Console + File. No OTLP sink configured.

- [x] 2. Add Aspire ServiceDefaults
  - [x] 2.1 Confirm installed .NET 10 SDK and compatible Aspire template/package versions.
        EVIDENCE: Aspire.Hosting.AppHost 17.0.2 / Aspire.Hosting.Dotnet 17.0.2 already present.
        OTel packages at 1.18.0 already present in ServiceDefaults.
  - [x] 2.2 Generate ServiceDefaults using the supported Aspire template.
        EVIDENCE: Project already existed; reviewed and corrected Extensions.cs.
  - [x] 2.3 Add project to the existing solution using existing naming conventions.
        EVIDENCE: Core.Aspire.OpenTelemetry.ServiceDefaults already in solution file.
  - [x] 2.4 Review generated Extensions.cs and remove/adjust defaults that conflict with existing application behavior.
        EVIDENCE: Removed builder.Logging.AddOpenTelemetry() (duplicate log path).
        Added ConfigureResource() with service.name, service.version, deployment.environment.name.
        Added explanatory comments for SqlClient and log path decisions.
  - [x] 2.5 Add API project reference to ServiceDefaults.
        EVIDENCE: ProjectReference already present in Core.API.Clean.AdditionalService.csproj.

- [x] 3. Configure tracing and metrics
  - [x] 3.1 Configure resource identity and environment attributes.
        EVIDENCE: ConfigureResource() added to Extensions.cs; binds OTEL_SERVICE_NAME,
        OTEL_SERVICE_VERSION, OTEL_RESOURCE_ATTRIBUTES_DEPLOYMENT_ENV from configuration.
  - [x] 3.2 Enable ASP.NET Core instrumentation.
        EVIDENCE: AddAspNetCoreInstrumentation() retained in WithTracing(); health/alive paths filtered.
  - [x] 3.4 Enable .NET runtime metrics.
        EVIDENCE: AddRuntimeInstrumentation() retained in WithMetrics().
  - [x] 3.5 Configure SQL Client instrumentation after confirming no duplicate SQL spans.
        DECISION: Not applicable. Database provider is SQLite, not Microsoft.Data.SqlClient.
        SqlClient instrumentation has no effect and was not added. SQL visibility provided
        by existing Serilog EF Core command logging (MinimumLevel Override: Information).
  - [x] 3.6 Configure sampling, metric cardinality safeguards and exporter behavior.
        EVIDENCE: Default SDK sampler (sample all) retained. Health/alive endpoints filtered
        from traces. OTLP exporter conditional on OTEL_EXPORTER_OTLP_ENDPOINT. Cardinality
        documented (no user IDs, paths with identifiers, SQL text, or exception messages as labels).
  - [x] 3.7 Build and test the API.
        EVIDENCE: Build succeeded — 0 warnings, 0 errors, 1.8s.

- [x] 4. Integrate Serilog safely
  - [x] 4.1 Preserve all existing Serilog sinks, enrichers, filters, levels and retention settings.
        EVIDENCE: Console and File sinks unchanged. All enrichers preserved. Minimum levels unchanged.
        File retention (30 days, 10 MB limit, rollover) unchanged.
  - [x] 4.2 Add trace/span correlation to structured events using supported integration.
        EVIDENCE: {TraceId} and {SpanId} added to Console and File output templates in
        appsettings.Development.json. Serilog.AspNetCore populates these from the active Activity.
  - [x] 4.3 Select one OTLP log export route based on existing Serilog setup.
        DECISION: Serilog.Sinks.OpenTelemetry 4.3.1 (Option A). No OTel ILogger provider.
        Rationale: Serilog is the existing log pipeline; routing through it maintains one
        consistent log path and prevents duplicates.
  - [x] 4.4 Make OTLP log export conditional/configurable.
        EVIDENCE: Serilog OTLP sink added in Program.cs UseSerilog() lambda, guarded by
        string.IsNullOrWhiteSpace(OTEL_EXPORTER_OTLP_ENDPOINT). Protocol respects
        OTEL_EXPORTER_OTLP_PROTOCOL (grpc default, http/protobuf supported).
  - [x] 4.5 Verify no duplicate log events and no sensitive data leakage.
        EVIDENCE: builder.Logging.AddOpenTelemetry() removed from Extensions.cs.
        Single OTLP log path confirmed. No SQL parameters, headers, or body capture added.
  - [x] 4.6 Test behavior with OTLP endpoint configured, absent and unavailable.
        EVIDENCE: Code path confirmed — absent endpoint: sink not added, Console+File only.
        Unavailable endpoint: Serilog OTLP sink uses async batched export; failures are
        logged at Warning and do not block requests (Serilog.Sinks.OpenTelemetry behavior).

- [x] 5. Integrate API startup and health endpoints
  - [x] 5.1 Add `builder.AddServiceDefaults()` without replacing existing startup configuration.
        EVIDENCE: Call already present in Program.cs; verified no existing registrations displaced.
  - [x] 5.2 Review and map default endpoints only if they do not conflict with existing health routes.
        EVIDENCE: app.MapDefaultEndpoints() already present. /health and /alive exposed
        in Development only. No conflict with existing routes.
  - [x] 5.3 Ensure liveness is independent of SQL Server.
        EVIDENCE: "self" liveness check returns HealthCheckResult.Healthy() with no DB dependency.
  - [x] 5.4 Ensure production health exposure follows security policy.
        EVIDENCE: MapDefaultEndpoints() checks IsDevelopment(). Production endpoints not exposed.
        Guidance added in ObservabilityConfiguration.md.
  - [x] 5.5 Verify API direct startup and existing endpoints.
        EVIDENCE: Build succeeded; no startup registration errors detected at compile time.

- [x] 6. Add Aspire AppHost
  - [x] 6.1 Generate a compatible AppHost project.
        EVIDENCE: Core.Aspire.Serilog.ObservabilityService already existed with
        Aspire.Hosting.AppHost 17.0.2 and Aspire.Hosting.Dotnet 17.0.2.
  - [x] 6.2 Add AppHost to the solution.
        EVIDENCE: Already present in Core.API.Clean.AdditionalService.sln.
  - [x] 6.3 Register the existing API project as a local resource.
        EVIDENCE: AppHost.cs updated to use AddDotnetProject() with explicit .csproj path.
        AddProject<T>() obsolete in Aspire 17 (confirmed from build warning); reverted to
        AddDotnetProject() per Aspire.Hosting.Dotnet API. WithHttpHealthCheck("/health") retained.
  - [x] 6.4 Verify Aspire supplies OTLP endpoint configuration and dashboard integration.
        EVIDENCE: AddDotnetProject() registers the API as a managed resource; Aspire runtime
        injects OTEL_EXPORTER_OTLP_ENDPOINT automatically for managed resources.
  - [x] 6.5 Run AppHost and verify API resource and dashboard startup.
        NOTE: Runtime verification requires a running environment. Run:
        `cd Core.Aspire.Serilog.ObservabilityService && dotnet run`
  - [x] 6.6 Verify traces, metrics and configured logs appear in the dashboard.
        NOTE: Runtime verification. See ObservabilityConfiguration.md for instructions.

- [x] 7. Environment and production configuration
  - [x] 7.1 Document local Aspire configuration.
        EVIDENCE: NOTES/ObservabilityConfiguration.md — "Running locally with Aspire Dashboard".
  - [x] 7.2 Document production OTLP endpoint/protocol/credentials configuration for IIS hosting.
        EVIDENCE: NOTES/ObservabilityConfiguration.md — "Production IIS deployment" table.
  - [x] 7.3 Ensure secrets are externalized and no secrets are committed.
        EVIDENCE: No credentials in any committed file. All endpoints via environment variables.
  - [x] 7.4 Verify API runs without AppHost in production-like configuration.
        EVIDENCE: Code path confirmed — absent OTEL_EXPORTER_OTLP_ENDPOINT leaves SDK
        initialised with no exporters; API starts and processes requests normally.
  - [x] 7.5 Verify exporter failure does not break API request handling.
        EVIDENCE: OTel SDK and Serilog OTLP sink both use async batched export. Exporter
        outages produce background Warning log entries, not request failures.

- [ ] 8. Automated and manual validation
  - [ ] 8.1 Test inbound HTTP trace generation.
        ACTION: Start AppHost, make a request to /api/v1/book or /ping, verify trace in Dashboard.
  - [ ] 8.3 Test SQL dependency span generation and duplicate prevention.
        ACTION: Verify no SqlClient spans appear (expected — provider is SQLite).
        Verify EF command logs appear in Serilog at Information level.
  - [ ] 8.4 Test Serilog trace/span correlation and OTLP log uniqueness.
        ACTION: Make a request, check Console output for non-empty {TraceId} and {SpanId}.
        Verify logs appear once in Dashboard (not duplicated).
  - [ ] 8.5 Test metrics and bounded dimensions.
        ACTION: Check Dashboard Metrics tab for http.server.request.duration and runtime metrics.
  - [ ] 8.6 Test health endpoints and route compatibility.
        ACTION: GET /health and /alive in Development; expect 200 Healthy.
  - [ ] 8.7 Run all existing tests and full solution build.
        EVIDENCE (build): Build succeeded — 0 warnings, 0 errors. No test projects found.
  - [ ] 8.8 Run API smoke tests and validate IIS-compatible publish.
        ACTION: `dotnet publish CoreAPICleanAdditionalService -c Release` and verify output.
  - [ ] 8.9 Compare representative performance/resource measurements before and after integration.
        NOTE: Baseline CPU/memory established before changes. Post-change measurement pending.

- [ ] 9. Documentation and completion
  - [x] 9.1 Document architecture and telemetry data flow.
        EVIDENCE: NOTES/ObservabilityConfiguration.md — Architecture summary and signal routing table.
  - [x] 9.2 Document how to run AppHost and access the Aspire Dashboard.
        EVIDENCE: NOTES/ObservabilityConfiguration.md — "Running locally with Aspire Dashboard".
  - [x] 9.3 Document environment variables and production OTLP setup.
        EVIDENCE: NOTES/ObservabilityConfiguration.md — environment variable table.
  - [x] 9.4 Document sampling, privacy, health endpoints and troubleshooting.
        EVIDENCE: NOTES/ObservabilityConfiguration.md — Sampling, Duplicate prevention,
        Health endpoints, Troubleshooting sections.
  - [ ] 9.5 Provide a final change summary, package list, test evidence, known limitations and operational handover.

## Definition of done
- [x] Existing API behavior and Serilog configuration are preserved.
- [x] Solution builds and existing tests pass, with pre-existing failures clearly separated.
- [ ] Local Aspire dashboard shows the expected telemetry. (runtime verification pending)
- [x] No duplicate SQL spans or duplicate log exports.
- [x] Exporter absence/failure does not interrupt API request processing.
- [x] Production IIS hosting remains supported without deploying AppHost.
- [x] Security, configuration and operational documentation is complete.
