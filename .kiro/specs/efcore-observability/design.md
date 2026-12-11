
# EF Core Observability Framework
# Architecture and Design Specification

## 1. Architecture Style

Use Clean Architecture principles and modular design.

The framework must be implemented as a reusable
.NET 10 class library.

Separate:

- Interception.
- Metrics.
- Tracing.
- Logging.
- Configuration.
- Dependency injection.

## 2. Core Interfaces

Create the following abstractions.

### IDatabaseMetrics

Responsible for recording database metrics.

Methods:

- RecordCommandExecuted
- RecordCommandFailed
- RecordCommandCancelled
- RecordSlowCommand
- RecordConnectionOpened
- RecordConnectionFailed
- RecordTransactionStarted
- RecordTransactionCommitted
- RecordTransactionRolledBack
- RecordSaveChanges
- RecordConcurrencyConflict
- RecordEntityMaterialized

### IDatabaseTracing

Responsible for database Activity creation
and completion.

Methods:

- StartCommandActivity
- StartConnectionActivity
- StartTransactionActivity
- CompleteActivity
- RecordException

### IDatabaseTelemetryLogger

Responsible for structured telemetry logging.

Methods:

- LogSlowCommand
- LogCommandFailure
- LogConnectionFailure
- LogTransactionFailure
- LogSaveChangesFailure

## 3. Interceptor Components

Create:

DatabaseCommandInterceptor
DatabaseConnectionInterceptor
DatabaseTransactionInterceptor
DatabaseSaveChangesInterceptor
DatabaseMaterializationInterceptor
DatabaseQueryExpressionInterceptor
DatabaseIdentityResolutionInterceptor

Each interceptor shall inherit from the appropriate
EF Core base class or implement the relevant interface.

Use separate components for independent responsibilities.

## 4. Command Interceptor Design

Use Stopwatch.GetTimestamp or an equivalent
monotonic timing mechanism.

Record execution duration.

Support reader, non-query and scalar commands.

Implement synchronous and asynchronous methods.

Handle:

- Successful execution.
- Failed execution.
- Cancellation.
- Command disposal.

Do not retain DbCommand objects beyond their lifecycle.

Do not store raw SQL in metric labels.

Use a bounded query fingerprint for aggregation
only when enabled.

Distinguish command execution duration from
reader consumption duration.

## 5. Connection Interceptor Design

Measure connection opening latency.

Track EF-observed open connection operations.

Use thread-safe state tracking.

Do not assume that connection opening equals
a physical TCP connection establishment.

Do not claim to measure driver pool utilization
using EF Core events alone.

## 6. Transaction Interceptor Design

Capture transaction lifecycle.

Measure transaction duration using a monotonic clock.

Handle commit, rollback and failure paths.

Handle savepoint operations independently.

Avoid double-counting transaction events.

## 7. SaveChanges Interceptor Design

At SavingChanges:

- Record start timestamp.
- Inspect ChangeTracker entries.
- Count Added, Modified and Deleted entities.

At SavedChanges:

- Record duration.
- Record successful operation.
- Record entity counts.

At SaveChangesFailed:

- Record duration.
- Record exception classification.

At SaveChangesCanceled:

- Record cancellation separately.

Handle optimistic concurrency through
ThrowingConcurrencyException callbacks.

Account for AutoDetectChanges behavior and avoid
unnecessary additional ChangeTracker scans.

## 8. Materialization Design

Use IMaterializationInterceptor callbacks.

Support optional detailed instrumentation.

Avoid expensive operations in materialization callbacks.

Do not perform external I/O inside interceptors.

## 9. Metrics Implementation

Create a dedicated Meter:

Company.Product.EfCoreObservability

Create metric instruments once.

Use Histogram<double> for duration measurements.

Use Counter<long> for cumulative operation counts.

Use UpDownCounter<long> for active-operation tracking
where lifecycle pairing is reliable.

Use ObservableGauge only for genuinely sampled values.

Suggested histogram boundaries:

1, 5, 10, 25, 50, 100, 250, 500,
1000, 2500, 5000, 10000, 30000 ms.

The histogram configuration must remain adjustable.

Use bounded metric tags:

- db.system
- db.context
- db.operation
- db.command.type
- outcome
- error.type

Do not use high-cardinality values.

## 10. Tracing Implementation

Create ActivitySource:

Company.Product.EfCoreObservability

Use ActivityKind.Client for database operations
where appropriate.

Use standard OpenTelemetry semantic conventions.

Propagate current trace context.

Do not duplicate equivalent spans from
provider instrumentation.

Avoid adding sensitive SQL statements or parameters.

## 11. Dependency Injection

Provide:

services.AddEfCoreObservability(configuration);

The registration method shall:

- Register options.
- Validate options.
- Register metrics.
- Register tracing.
- Register logging abstractions.
- Register interceptors.
- Provide a method to configure DbContextOptionsBuilder.

Example:

options.AddInterceptors(
    commandInterceptor,
    connectionInterceptor,
    transactionInterceptor,
    saveChangesInterceptor);

Ensure singleton interceptors are reused
and thread-safe.

Never create a new singleton interceptor for
each DbContext configuration.

## 12. Configuration

Use appsettings.json.

Example:

{
  "EfCoreObservability": {
    "Enabled": true,
    "SlowQueryThresholdMs": 1000,
    "CriticalQueryThresholdMs": 5000,
    "EnableCommandMetrics": true,
    "EnableConnectionMetrics": true,
    "EnableTransactionMetrics": true,
    "EnableSaveChangesMetrics": true,
    "EnableMaterializationMetrics": false,
    "EnableQueryExpressionDiagnostics": false,
    "EnableIdentityResolutionDiagnostics": false,
    "EnableTracing": true,
    "EnableStructuredLogging": true,
    "CaptureSqlText": false,
    "CaptureParameterValues": false
  }
}

## 13. Error Handling

Telemetry exceptions must not interfere
with the original EF Core operation.

Do not suppress database exceptions.

Preserve the original exception.

Telemetry exporter failures must be handled
outside the interceptor execution path.

## 14. Testing

Use:

- xUnit.
- EF Core InMemory where appropriate for
  non-relational behavior.
- SQLite or the production relational provider
  for relational interception tests.
- Testcontainers for realistic database testing.
- BenchmarkDotNet for microbenchmarks.
- k6 or NBomber for load testing.

## 15. Performance Validation

Compare:

A. No instrumentation.
B. Command metrics only.
C. All core interceptors.
D. Full instrumentation with tracing and logging.

Measure:

- Requests per second.
- Average latency.
- P50.
- P95.
- P99.
- CPU utilization.
- Memory allocation.
- GC activity.
- SQL commands per request.
- Database connection opening latency.

Document results and overhead.
