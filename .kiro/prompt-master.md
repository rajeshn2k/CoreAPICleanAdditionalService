
# Kiro Implementation Instructions

You are acting as a Senior .NET Solution Architect
and OpenTelemetry Engineer.

Implement the feature documented in:

.kiro/specs/add-aspire-opentelemetry/

Follow the Specification-Driven Development workflow.

## Step 1: Assessment

Before making any changes:

1. Inspect the complete existing solution.
2. Read all steering files.
3. Read requirements.md, design.md and tasks.md.
4. Inspect Program.cs and existing Serilog configuration.
5. Inspect existing HttpClient registrations.
6. Identify package compatibility issues.
7. Identify any potential breaking changes.

Do not modify source code during this phase.

Present an assessment report and proposed
implementation changes.

## Step 2: Architecture Review

Confirm the following architecture:

- Existing ASP.NET Core MVC application.
- Existing .NET 10 target framework.
- Existing Kestrel hosting.
- Existing HttpClient implementation.
- Existing Serilog logging.
- New ServiceDefaults project.
- New Aspire AppHost project.
- OpenTelemetry OTLP exporters.
- Aspire Dashboard for local observability.

Do not introduce alternative architecture.

## Step 3: Implementation

Implement the specification in phases.

Follow tasks.md in dependency order.

Before modifying an existing file:

- Understand its existing implementation.
- Preserve existing behavior.
- Avoid unnecessary changes.
- Explain any required configuration changes.

Implement:

1. ServiceDefaults.
2. OpenTelemetry tracing.
3. OpenTelemetry metrics.
4. HttpClient instrumentation.
5. ASP.NET Core instrumentation.
6. Runtime instrumentation.
7. Kestrel metrics.
8. Serilog OTLP integration.
9. Trace and log correlation.
10. Aspire AppHost.

## Step 4: Logging Protection

Serilog must remain the existing logging framework.

Do not replace it.

Preserve existing sinks.

Avoid duplicate log exports.

Ensure that logs can be correlated with
distributed traces.

## Step 5: Testing Restrictions

Do not introduce:

- xUnit
- NUnit
- MSTest
- Unit-testing projects
- Unit-test packages

Perform build verification and manual
runtime smoke testing only.

## Step 6: Validation

Execute:

dotnet restore

dotnet build

Start the MVC application independently.

Start the application using Aspire AppHost.

Verify:

- Dashboard accessibility.
- Incoming HTTP traces.
- Outgoing HttpClient traces.
- Trace propagation.
- ASP.NET Core metrics.
- Runtime metrics.
- Kestrel metrics.
- Serilog logs.
- Trace and log correlation.
- Existing application functionality.

Document any metrics that cannot be
observed and explain why.

## Step 7: Completion Report

Provide:

1. Final solution architecture.
2. List of new projects.
3. List of modified files.
4. NuGet dependencies and versions.
5. OpenTelemetry configuration details.
6. Serilog integration details.
7. Aspire Dashboard access instructions.
8. Build results.
9. Manual validation results.
10. Outstanding issues and limitations.

Do not mark a task complete unless
its implementation and validation
have been verified.

Do not make assumptions about existing
application configuration.

Follow the requirements and design
specifications strictly.
