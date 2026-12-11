
# Product Steering – EF Core Observability

## Product Vision

Build an enterprise-grade, reusable database observability and
performance monitoring framework for .NET 10 applications using EF Core 10.

## Business Objectives

- Measure database performance.
- Identify slow queries and SQL timeouts.
- Measure database throughput.
- Identify connection and transaction bottlenecks.
- Identify excessive database operations.
- Support application scalability analysis.
- Provide distributed tracing and correlation.
- Support production troubleshooting.

## Target Users

- .NET Developers
- Software Architects
- Technical Leads
- DevOps Engineers
- Site Reliability Engineers

## Non-Functional Requirements

- Production-safe instrumentation.
- Minimal performance overhead.
- Thread-safe implementation.
- Configurable telemetry collection.
- No dependency on business entities.
- Secure handling of SQL information.
- Support synchronous and asynchronous EF operations.
- Support multiple DbContext types.
- Support configurable telemetry exporters.
