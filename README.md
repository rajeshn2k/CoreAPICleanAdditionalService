# Kiro SDD package: Aspire + OpenTelemetry for existing .NET 10 API

## Contents
- `.kiro/steering/`: persistent repository instructions for Kiro.
- `.kiro/specs/aspire-otel-observability/`: feature requirements, architecture design, and implementation tasks.

## How to use
1. Back up or commit the existing solution before starting.
2. Extract this package into the root of the existing repository. Merge the `.kiro` directory if one already exists; do not overwrite existing steering files without reviewing them.
3. Open the repository root in Kiro.
4. Create/open the Feature Spec `aspire-otel-observability` and select **Design-First**.
5. Ask Kiro to review the supplied design and requirements against the actual repository. Have it report discovery findings and unresolved decisions before code changes.
6. Review and approve the requirements/design.
7. Execute tasks incrementally, reviewing each task and running builds/tests at the checkpoints.

## Initial Kiro prompt

Read all `.kiro/steering/*.md` files and `.kiro/specs/aspire-otel-observability/*.md`.

This is an existing .NET 10 ASP.NET Core Web API using Serilog, EF Core and SQL Server, with an existing IIS hosting context. Implement the approved Aspire and OpenTelemetry integration incrementally.

First perform repository discovery only. Do not modify code yet. Report:
- solution/project structure and actual project names;
- current Serilog packages, sinks, enrichers and bootstrap order;
- existing Application Insights/OpenTelemetry instrumentation, if any;
- EF Core interceptors and SQL instrumentation;
- health endpoints and middleware ordering;
- SDK/package management conventions and compatible Aspire version;
- proposed OTLP log strategy and SQL span strategy, including duplicate prevention;
- baseline build/test results.

Ask for approval on unresolved architectural decisions before making changes. After approval, follow `tasks.md` in order. Preserve all existing application behavior and Serilog configuration. Do not invent project names, package versions, endpoints, credentials, or test results.

## Important
The package is a repository-aware implementation specification, not a claim that the existing solution has already been inspected or modified. Kiro must adapt project names and package versions to the actual repository.
