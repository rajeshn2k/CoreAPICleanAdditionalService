# Product Steering: Existing API Observability

## Product context
This repository contains an existing ASP.NET Core Web API targeting .NET 10. The API already uses Serilog for structured application logging, Entity Framework Core, and SQL Server.

The goal is to add .NET Aspire and OpenTelemetry incrementally to improve local developer visibility and provide a standards-based telemetry pipeline suitable for production exporters.

## Outcomes
- Distributed traces for inbound ASP.NET Core requests and outbound HTTP calls.
- Runtime, ASP.NET Core, and HTTP client metrics.
- Structured logs correlated with trace and span identifiers.
- SQL dependency visibility without duplicate database spans.
- Local telemetry visualization through the Aspire Dashboard.
- A configurable production OTLP export path without requiring Aspire AppHost in production.

## Non-goals
- Rewriting business logic, controllers, endpoints, DTOs, or persistence behavior.
- Replacing Serilog with another application logging framework.
- Requiring production workloads to run under Aspire AppHost.
- Introducing a new database, message broker, cache, or microservice decomposition.
- Sending secrets, credentials, connection strings, request bodies, or personal data as telemetry attributes.

## Compatibility and preservation
The existing API must continue to build, start, and behave as before when telemetry export is disabled or no OTLP endpoint is configured. Existing Serilog sinks, filters, enrichers, retention policies, and log levels must be preserved unless a specific change is approved.
