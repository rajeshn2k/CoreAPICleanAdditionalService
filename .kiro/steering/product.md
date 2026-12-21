
# Product Context

## Application Overview

This is an existing ASP.NET Core MVC web application
targeting .NET 10.

The application provides web-based functionality using
the ASP.NET Core MVC architecture.

## Existing Technology Stack

- .NET 10
- ASP.NET Core MVC
- Kestrel web server
- HttpClient for external API communication
- Serilog for application logging
- C#
- Dependency Injection
- Configuration through appsettings.json
  and environment variables

## Current Application Characteristics

1. This is an existing application.
2. The application is already operational.
3. The application uses Kestrel for hosting.
4. HttpClient is used to communicate with APIs.
5. Serilog is already implemented.
6. No unit-testing framework is implemented.
7. No unit tests should be introduced as part
   of this enhancement.

## Enhancement Objective

Introduce .NET Aspire and OpenTelemetry into
the existing application.

The objective is to implement centralized
observability covering:

- Distributed tracing
- Application metrics
- HTTP request telemetry
- Outgoing HttpClient telemetry
- .NET runtime metrics
- Kestrel metrics
- Structured log correlation

Aspire Dashboard must be used to visualize
telemetry during local development.

## Scope Restrictions

Do not rewrite the existing application.

Do not replace ASP.NET Core MVC with another
application architecture.

Do not replace Kestrel.

Do not replace Serilog.

Do not modify existing MVC business functionality.

Do not introduce unnecessary architectural
dependencies.

Do not introduce a unit-testing framework.
