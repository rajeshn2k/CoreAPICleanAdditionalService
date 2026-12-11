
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

### IDbErrorClassifier

Responsible for classifying provider exceptions into
a bounded DatabaseErrorType enumeration.

Methods:

- Classify(Exception exception) → DatabaseErrorType

A SqliteErrorClassifier implementation shall be provided
for the SQLite provider. The classifier is injectable
so that alternative providers can supply their own
implementation without modifying interceptor code.

## 3. Interceptor Components

Create:

DatabaseCommandInterceptor
DatabaseConnectionInterceptor
DatabaseTransactionInterceptor
DatabaseSaveChangesInterceptor
DatabaseMaterializationInterceptor
DatabaseQueryExpressionInterceptor
DatabaseIdentityResolutionInterceptor
SqliteErrorClassifier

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

Thread safety: store per-command timing state in a
ConcurrentDictionary<Guid, long> keyed on
CommandEventData.CommandId. Never use instance fields
or ThreadLocal<T> for per-command state. Remove entries
in all terminal paths (Executed, Failed, Canceled) to
prevent dictionary growth under errors.

## 5. Connection Interceptor Design

Measure connection opening latency.

Track EF-observed open connection operations.

Use thread-safe state tracking.

Thread safety: store per-connection timing state using
ConditionalWeakTable<DbConnection, ConnectionState>.
This avoids retaining disposed connections and is
lock-striped internally.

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

Thread safety: store per-transaction timing state using
ConditionalWeakTable<DbTransaction, TransactionState>.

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

Thread safety: store per-SaveChanges state using
ConditionalWeakTable<DbContext, SaveChangesState>.
When AddDbContextPool is used, DbContext instances are
reused across requests. The ConditionalWeakTable entry
must be removed at the end of every SaveChanges path
(success, failure, or cancellation) to prevent stale
state from carrying into the next request on a pooled
context.

## 8. Materialization Design

Use IMaterializationInterceptor callbacks.

IMaterializationInterceptor exposes CreatingInstance
and InitializedInstance. There is no built-in timing
hook. Duration measurement requires storing a start
timestamp in CreatingInstance and computing elapsed
time in InitializedInstance.

Thread safety: store per-entity timing state using
ConditionalWeakTable<object, MaterializationTimingState>
to avoid memory leaks when entities are garbage collected.

The EnableMaterializationMetrics flag gates entity count
recording. The separate EnableDetailedMaterializationTiming
flag gates duration measurement. Both default to false.

Avoid expensive operations in materialization callbacks.

Do not perform external I/O inside interceptors.

## 9. Metrics Implementation

Create a dedicated Meter:

AdditionalService.EfCore.Observability

Create metric instruments once.

Use Histogram<double> for duration measurements.

Use Counter<long> for cumulative operation counts.

Use UpDownCounter<long> for active-operation tracking
where lifecycle pairing is reliable.

Use ObservableGauge only for genuinely sampled values.

Default histogram boundaries (milliseconds):

1, 5, 10, 25, 50, 100, 250, 500,
1000, 2500, 5000, 10000, 30000

The histogram boundary configuration must remain
adjustable via EfCoreObservabilityOptions.HistogramBoundariesMs.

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

AdditionalService.EfCore.Observability

Use ActivityKind.Client for database operations
where appropriate.

Use standard OpenTelemetry semantic conventions.

Propagate current trace context.

Do not duplicate equivalent spans from
provider instrumentation.

The host application must not register
AddEntityFrameworkCoreInstrumentation() from the
OpenTelemetry .NET contrib packages alongside this
framework. Doing so will produce duplicate database
spans per command. Set EnableTracing: false in
EfCoreObservabilityOptions if the OTel EF Core
instrumentation package is preferred instead.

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
- Register interceptors as singletons.
- Register IDbErrorClassifier as singleton
  (SqliteErrorClassifier by default).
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

The host application must add the following packages
to enable OTLP export. The observability library must
not take a direct dependency on these packages:

- OpenTelemetry.Extensions.Hosting
- OpenTelemetry.Exporter.OpenTelemetryProtocol

The host must register the Meter and ActivitySource
with the OpenTelemetry SDK using:

builder.Services.AddOpenTelemetry()
    .WithMetrics(m => m.AddMeter(
        "AdditionalService.EfCore.Observability"))
    .WithTracing(t => t.AddSource(
        "AdditionalService.EfCore.Observability"));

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
    "EnableDetailedMaterializationTiming": false,
    "EnableQueryExpressionDiagnostics": false,
    "EnableIdentityResolutionDiagnostics": false,
    "EnableTracing": true,
    "EnableStructuredLogging": true,
    "CaptureSqlText": false,
    "CaptureParameterValues": false,
    "MaxQueryFingerprintLengthChars": 200,
    "HistogramBoundariesMs": [
      1, 5, 10, 25, 50, 100, 250, 500,
      1000, 2500, 5000, 10000, 30000
    ]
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
