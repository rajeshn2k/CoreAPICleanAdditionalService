
# Technology Steering

## Platform

- .NET 10
- C# 14
- Entity Framework Core 10
- ASP.NET Core Web API
- Microsoft.Extensions.DependencyInjection

## Observability

- System.Diagnostics.Metrics
- System.Diagnostics.ActivitySource
- Microsoft.Extensions.Logging
- OpenTelemetry
- OpenTelemetry OTLP Exporter

## EF Core Interception

Use the following:

- DbCommandInterceptor
- DbConnectionInterceptor
- DbTransactionInterceptor
- SaveChangesInterceptor
- IMaterializationInterceptor
- IQueryExpressionInterceptor
- IIdentityResolutionInterceptor (optional)

## Coding Standards

- Follow SOLID principles.
- Apply dependency inversion.
- Prefer composition over inheritance where appropriate.
- Use asynchronous APIs.
- Implement CancellationToken support.
- Use strongly typed configuration.
- Use structured logging.
- Avoid static mutable state.
- Avoid business logic in interceptors.
- Do not expose SQL parameter values.
- Avoid high-cardinality metric labels.
- Avoid unnecessary allocations.
- Implement sync and async interception paths.
- Use nullable reference types.
- Use XML documentation for public APIs.
- Follow Microsoft .NET coding conventions.

## Design Principles

Interceptors must observe database operations without changing
the default EF Core execution behavior.

Do not suppress or modify database commands.

All telemetry collection must be configurable.
