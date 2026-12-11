
# EF Core Observability Framework
# Requirements Specification

## 1. Overview

Build a reusable enterprise-grade EF Core 10 observability
framework for .NET 10 applications.

The framework shall instrument EF Core database operations
and expose metrics, traces and structured logs.

The framework must support multiple DbContext instances
and must not introduce business logic dependencies.

## 2. Functional Requirements

### FR-001: Database Command Interception

The system shall implement DbCommandInterceptor.

The interceptor shall capture:

- Command execution count.
- Command execution duration.
- Command failures.
- Command cancellations.
- SQL timeout exceptions.
- Command type.
- Command source.
- DbContext type.
- Query fingerprint.

The interceptor shall support:

- ReaderExecuting / ReaderExecutingAsync.
- ReaderExecuted / ReaderExecutedAsync.
- NonQueryExecuting / NonQueryExecutingAsync.
- NonQueryExecuted / NonQueryExecutedAsync.
- ScalarExecuting / ScalarExecutingAsync.
- ScalarExecuted / ScalarExecutedAsync.
- CommandFailed / CommandFailedAsync.
- CommandCanceled / CommandCanceledAsync.

The system shall not modify SQL commands.

### FR-002: Slow Query Detection

The system shall support configurable slow query thresholds.

Default threshold: 1000 milliseconds.

The system shall:

- Record slow query count.
- Record query execution duration.
- Log slow query events.
- Identify query fingerprints.
- Support warning thresholds.
- Support critical thresholds.

Thresholds must be configurable through application settings.

### FR-003: Connection Monitoring

The system shall implement DbConnectionInterceptor.

The system shall capture:

- Connection creation.
- Connection opening.
- Connection opened.
- Connection opening duration.
- Connection opening failures.
- Connection closing.
- Connection closed.

Connection measurements must not be interpreted as
actual ADO.NET pool utilization.

### FR-004: Transaction Monitoring

The system shall implement DbTransactionInterceptor.

The system shall capture:

- Transaction creation.
- Transaction start.
- Transaction commit.
- Transaction rollback.
- Transaction failures.
- Transaction duration.
- Savepoint operations.

### FR-005: SaveChanges Monitoring

The system shall implement SaveChangesInterceptor.

The system shall capture:

- SaveChanges invocation count.
- SaveChanges duration.
- Successful operations.
- Failed operations.
- Cancelled operations.
- Added entity count.
- Modified entity count.
- Deleted entity count.
- Optimistic concurrency conflicts.

### FR-006: Entity Materialization Monitoring

The system shall implement IMaterializationInterceptor.

The system shall support configurable entity materialization
monitoring.

The system shall capture:

- Materialized entity count.
- Entity type.
- Materialization duration, when enabled.

Detailed materialization instrumentation shall be
disabled by default if its overhead is significant.

### FR-007: Query Expression Diagnostics

The system shall implement IQueryExpressionInterceptor
as an optional diagnostic component.

It shall capture query-expression interception activity
without modifying application query behavior.

It shall not claim to measure complete SQL execution time.

### FR-008: Identity Resolution Diagnostics

The system shall optionally support
IIdentityResolutionInterceptor.

Identity resolution monitoring shall be independently
configurable.

### FR-009: Metrics Collection

The system shall use System.Diagnostics.Metrics.

The system shall publish:

- Counters.
- Histograms.
- UpDownCounters where appropriate.

Metric instruments shall be created once and reused.

Metric names shall follow a consistent naming convention.

### FR-010: Distributed Tracing

The system shall use ActivitySource.

Each database operation shall support correlation with
the current distributed trace.

Trace information shall include:

- TraceId.
- SpanId.
- Database operation.
- DbContext type.
- Command type.
- Execution duration.
- Operation outcome.

The system shall not create duplicate database spans
when equivalent provider instrumentation is already enabled.

### FR-011: Structured Logging

The system shall use ILogger.

It shall support:

- Information logs for important operations.
- Warning logs for slow queries.
- Error logs for database failures.
- Debug logs for detailed diagnostics.

Logs shall use structured properties.

Raw SQL and parameter values shall not be logged by default.

### FR-012: Configuration

The system shall support configuration through
IOptionsMonitor or an appropriate options abstraction.

Configuration shall include:

- Enable/disable instrumentation.
- Enable/disable individual interceptors.
- Slow query threshold.
- Critical query threshold.
- Enable detailed materialization metrics.
- Enable detailed materialization timing (independent of
  materialization metrics; default disabled).
- Enable tracing.
- Enable structured logging.
- Enable query fingerprints.
- Configure sampling strategy (delegated to OpenTelemetry SDK).
- Configure sensitive-data protection.
- Histogram bucket boundaries for duration measurements.
  Default: [1, 5, 10, 25, 50, 100, 250, 500, 1000, 2500,
  5000, 10000, 30000] milliseconds.
- Maximum query fingerprint length in characters.
  Default: 200.

Invalid configuration shall be reported during startup
validation where possible.

### FR-013: Dependency Injection

The system shall expose an extension method:

services.AddEfCoreObservability(configuration);

The framework shall support registration with
AddDbContext and AddDbContextPool where applicable.

Interceptor instances shall follow correct EF Core
lifetime and thread-safety requirements.

When registered with AddDbContextPool, interceptors
must be stateless per DbContext lifecycle. Per-operation
timing state must be keyed on a request-scoped token
(CommandId, DbConnection, or DbTransaction) and must
never be stored in an instance field keyed on the
DbContext instance itself.

### FR-014: Multiple DbContext Support

The system shall support multiple DbContext types.

Metrics shall identify the DbContext type using
a bounded-cardinality dimension.

### FR-015: Cancellation Handling

The system shall distinguish between:

- Successful commands.
- Failed commands.
- Cancelled commands.
- Timed-out commands.

Cancellation shall not be incorrectly counted as
an ordinary database failure.

### FR-016: Error Classification

The system shall classify database errors into:

- Timeout.
- Connection failure.
- Deadlock.
- Constraint violation.
- Concurrency conflict.
- Cancellation.
- Other database exceptions.

Provider-specific error classification shall be isolated
behind an abstraction.

### FR-018: Provider Error Classification Interface

The system shall define an IDbErrorClassifier interface
that maps provider-specific exceptions to a bounded
DatabaseErrorType enumeration.

The interface shall expose:

- Classify(Exception exception) → DatabaseErrorType

A SqliteErrorClassifier implementation shall be provided
for the SQLite provider using SqliteException.SqliteErrorCode.

The interface must be injectable to support alternative
provider classifiers without modifying interceptor code.

DatabaseErrorType shall include:

- Timeout
- ConnectionFailure
- Deadlock
- ConstraintViolation
- ConcurrencyConflict
- Cancellation
- Other

### FR-017: Telemetry Export

The framework shall expose standard .NET metrics
and tracing APIs.

The application shall be able to export telemetry through
an OpenTelemetry-compatible exporter.

The core framework shall not require a specific
dashboard or monitoring vendor.

## 3. Non-Functional Requirements

### NFR-001: Performance

Instrumentation shall introduce minimal overhead.

### NFR-002: Thread Safety

All shared interceptor and metric components shall
be thread-safe.

### NFR-003: Scalability

The framework shall support concurrent requests
and multiple DbContext instances.

### NFR-004: Security

The framework shall never expose:

- Database passwords.
- Connection strings.
- SQL parameter values.
- Authentication tokens.
- Personally identifiable information.

### NFR-005: Cardinality

Metric dimensions shall use bounded values.

Do not use:

- Raw SQL.
- Query parameter values.
- Customer IDs.
- Order IDs.
- Request IDs.
- Trace IDs.

as metric labels.

### NFR-006: Reliability

Telemetry failures shall not cause application
database operations to fail.

### NFR-007: Maintainability

The implementation shall follow SOLID principles
and maintain clear project boundaries.

### NFR-008: Compatibility

The implementation shall target .NET 10 and
EF Core 10-compatible provider packages.

## 4. Out of Scope

The following shall not be implemented in the
initial release:

- Automatic SQL optimization.
- Automatic query rewriting.
- Automatic retry policies.
- Database schema changes.
- Business auditing.
- Database connection pool manipulation.
- Automatic database scaling.
- Automatic query suppression.

## 5. Acceptance Criteria

AC-001: All registered EF Core contexts shall use
the configured observability interceptors.

AC-002: Successful SQL commands shall increment
the executed command counter.

AC-003: SQL command duration shall be recorded
in milliseconds.

AC-004: Slow queries shall generate warning events
when the configured threshold is exceeded.

AC-005: SQL exceptions shall be classified correctly.

AC-006: Connection opening duration shall be recorded.

AC-007: Transaction commits and rollbacks shall
be measured.

AC-008: SaveChanges operations shall report
duration and entity state counts.

AC-009: HTTP requests and database operations
shall be correlatable through distributed tracing.

AC-010: Telemetry must not expose sensitive information.

AC-011: Instrumentation must support asynchronous
EF Core operations.

AC-012: Instrumentation must not change the
default database execution behavior.

AC-013: Instrumentation failures must not cause
business operations to fail.

AC-014: Instrumentation overhead must not exceed 2%
throughput reduction and 5% P99 latency increase
compared to an uninstrumented baseline, measured
under a sustained load of 100 concurrent API requests.
Results must be documented.

AC-015: Unit, integration and load tests must pass.

AC-016: When EnableSensitiveDataLogging is active on the
host DbContext, the observability framework must not
capture, record, or emit SQL parameter values through
any telemetry channel (metrics, traces, or logs).
A test must verify this using an intercepted command
with known parameter values.
