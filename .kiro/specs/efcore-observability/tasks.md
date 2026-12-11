
# EF Core Observability
# Implementation Tasks

## Phase 1: Project Foundation

- [x] 1.1 Create observability class library.
- [x] 1.2 Configure .NET 10 and nullable reference types.
- [x] 1.3 Add compatible EF Core 10 dependencies.
- [x] 1.4 Create project folder structure.
- [x] 1.5 Create configuration options including
       HistogramBoundariesMs and MaxQueryFingerprintLengthChars.
- [x] 1.6 Create options validation.
- [x] 1.7 Create core telemetry abstractions
       (IDatabaseMetrics, IDatabaseTracing,
       IDatabaseTelemetryLogger, IDbErrorClassifier).
- [x] 1.8 Create dependency injection extensions.
- [x] 1.9 Build and validate the library.
- [x] 1.10 Remove EnableSensitiveDataLogging() and
        LogTo(Console.WriteLine) from the host
        DependencyInjection.cs. Validate existing API
        behaviour is unchanged. This task is a
        prerequisite gate for Phase 10.
- [x] 1.11 Enable nullable reference types in the new
        observability library. Document nullable boundary
        decisions at the DI integration point with the
        existing nullable-disabled projects.
- [x] 1.12 Define DatabaseErrorType enum. Implement
        IDbErrorClassifier interface. Implement
        SqliteErrorClassifier using
        SqliteException.SqliteErrorCode. Register
        as singleton.

## Phase 2: Metrics Infrastructure

- [x] 2.1 Create Meter provider using the name
       AdditionalService.EfCore.Observability.
- [x] 2.2 Implement database command counters.
- [x] 2.3 Implement database duration histograms with
       configurable bucket boundaries.
- [x] 2.4 Implement connection metrics.
- [x] 2.5 Implement transaction metrics.
- [x] 2.6 Implement SaveChanges metrics.
- [x] 2.7 Implement materialization metrics.
- [x] 2.8 Implement concurrency metrics.
- [x] 2.9 Validate metric names and tags.
- [ ] 2.10 Create metrics unit tests.

## Phase 3: Command Interceptor

- [x] 3.1 Implement DatabaseCommandInterceptor.
- [x] 3.2 Implement reader interception.
- [x] 3.3 Implement non-query interception.
- [x] 3.4 Implement scalar interception.
- [x] 3.5 Implement synchronous methods.
- [x] 3.6 Implement asynchronous methods.
- [x] 3.7 Implement command failure handling using
       IDbErrorClassifier for error type classification.
- [x] 3.8 Implement command cancellation handling.
       Distinguish OperationCanceledException from
       timeout-originated exceptions.
- [x] 3.9 Implement timeout classification via
       IDbErrorClassifier.
- [x] 3.10 Implement slow query detection against
        SlowQueryThresholdMs and CriticalQueryThresholdMs.
- [x] 3.11 Implement query fingerprinting capped to
        MaxQueryFingerprintLengthChars.
- [ ] 3.12 Implement reader lifecycle measurements.
- [ ] 3.13 Create command interceptor unit tests.
        Include test: singleton interceptor under
        50 concurrent commands produces no state
        corruption in ConcurrentDictionary.

## Phase 4: Connection Interceptor

- [x] 4.1 Implement DatabaseConnectionInterceptor.
- [x] 4.2 Capture connection opening duration.
- [x] 4.3 Capture connection failures.
- [x] 4.4 Capture connection closing events.
- [x] 4.5 Implement active EF-observed connection tracking.
- [x] 4.6 Test sync and async paths.
- [ ] 4.7 Create connection interceptor tests.

## Phase 5: Transaction Interceptor

- [x] 5.1 Implement DatabaseTransactionInterceptor.
- [x] 5.2 Capture transaction start.
- [x] 5.3 Capture transaction commit.
- [x] 5.4 Capture transaction rollback.
- [x] 5.5 Capture transaction duration.
- [x] 5.6 Capture transaction failures.
- [x] 5.7 Implement savepoint monitoring.
- [ ] 5.8 Create transaction interceptor tests.

## Phase 6: SaveChanges Interceptor

- [x] 6.1 Implement DatabaseSaveChangesInterceptor.
- [x] 6.2 Capture SaveChanges start time.
- [x] 6.3 Count Added entities.
- [x] 6.4 Count Modified entities.
- [x] 6.5 Count Deleted entities.
- [x] 6.6 Capture SaveChanges duration.
- [x] 6.7 Handle failures and cancellations.
- [x] 6.8 Handle concurrency conflicts.
- [ ] 6.9 Create SaveChanges interceptor tests.

## Phase 7: Advanced EF Core Diagnostics

- [x] 7.1 Implement materialization interceptor using
       ConditionalWeakTable for per-entity timing state.
       Gate entity count on EnableMaterializationMetrics.
       Gate duration on EnableDetailedMaterializationTiming.
- [x] 7.2 Implement query expression interceptor.
- [x] 7.3 Implement identity resolution interceptor.
- [x] 7.4 Make advanced diagnostics independently configurable.
- [ ] 7.5 Create advanced interceptor tests.

## Phase 8: Distributed Tracing

- [x] 8.1 Create ActivitySource named
       AdditionalService.EfCore.Observability.
- [x] 8.2 Implement database command spans.
- [x] 8.3 Implement connection spans where appropriate.
- [x] 8.4 Implement transaction spans.
- [x] 8.5 Propagate trace correlation.
- [x] 8.6 Add standard database attributes.
- [x] 8.7 Prevent duplicate spans. Document that the host
       must not add AddEntityFrameworkCoreInstrumentation()
       alongside this framework.
- [ ] 8.8 Validate traces using an OpenTelemetry exporter.

## Phase 9: Structured Logging

- [x] 9.1 Implement structured logging.
- [x] 9.2 Implement slow query warning events.
- [x] 9.3 Implement timeout logging.
- [x] 9.4 Implement connection failure logging.
- [x] 9.5 Implement transaction failure logging.
- [x] 9.6 Implement configurable log levels.
- [x] 9.7 Validate sensitive information filtering.

## Phase 10: API Integration

PREREQUISITE: Task 1.10 (disable sensitive data logging)
must be complete before starting this phase.

- [x] 10.1 Integrate the observability library into the API.
- [x] 10.2 Register all interceptors.
- [x] 10.3 Configure DbContext integration using
        AddObservabilityToDbContext extension.
- [x] 10.4 Configure OpenTelemetry metrics. Add
        OpenTelemetry.Extensions.Hosting and
        OpenTelemetry.Exporter.OpenTelemetryProtocol to
        the API project. Register the meter name
        AdditionalService.EfCore.Observability.
- [x] 10.5 Configure OpenTelemetry tracing. Register the
        ActivitySource AdditionalService.EfCore.Observability.
        Do not add AddEntityFrameworkCoreInstrumentation().
- [x] 10.6 Configure structured logging.
- [ ] 10.7 Validate multiple DbContext support.
- [ ] 10.8 Validate pooled DbContext support. Verify no
        stale SaveChanges state carries across pool reuse.

## Phase 11: Integration Testing

- [ ] 11.1 Test successful SELECT commands.
- [ ] 11.2 Test INSERT commands.
- [ ] 11.3 Test UPDATE commands.
- [ ] 11.4 Test DELETE commands.
- [ ] 11.5 Test SQL timeout scenarios.
- [ ] 11.6 Test connection failure scenarios.
- [ ] 11.7 Test transaction rollback.
- [ ] 11.8 Test SaveChanges failure.
- [ ] 11.9 Test concurrency conflicts.
- [ ] 11.10 Test cancellation. Verify OperationCanceledException
         is counted separately from database failures.
- [ ] 11.11 Test distributed trace correlation.
- [ ] 11.12 Verify singleton interceptors function correctly
         under 50 concurrent scoped DbContext requests.
         Confirm no captured-dependency exceptions and no
         metric state corruption in ConcurrentDictionary.
- [ ] 11.13 Execute a parameterised query and verify no
         parameter values appear in logged output, metric
         tags, or trace attributes (AC-016).

## Phase 12: Performance and Load Testing

- [ ] 12.1 Establish uninstrumented baseline.
- [ ] 12.2 Benchmark individual interceptors.
- [ ] 12.3 Measure telemetry overhead.
- [ ] 12.4 Measure memory allocations.
- [ ] 12.5 Measure CPU overhead.
- [ ] 12.6 Run concurrent API load tests.
- [ ] 12.7 Measure throughput.
- [ ] 12.8 Measure P50/P95/P99 latency.
- [ ] 12.9 Identify telemetry bottlenecks.
- [ ] 12.10 Document performance results.

## Phase 13: Documentation and Release

- [ ] 13.1 Create architecture documentation.
- [ ] 13.2 Document configuration options.
- [ ] 13.3 Document DI registration.
- [ ] 13.4 Document metric catalogue.
- [ ] 13.5 Document tracing integration.
- [ ] 13.6 Document production deployment.
- [ ] 13.7 Create example API application.
- [ ] 13.8 Complete final acceptance validation.
