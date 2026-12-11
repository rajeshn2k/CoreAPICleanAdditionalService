
# EF Core Observability
# Implementation Tasks

## Phase 1: Project Foundation

- [ ] 1.1 Create observability class library.
- [ ] 1.2 Configure .NET 10 and nullable reference types.
- [ ] 1.3 Add compatible EF Core 10 dependencies.
- [ ] 1.4 Create project folder structure.
- [ ] 1.5 Create configuration options.
- [ ] 1.6 Create options validation.
- [ ] 1.7 Create core telemetry abstractions.
- [ ] 1.8 Create dependency injection extensions.
- [ ] 1.9 Build and validate the library.

## Phase 2: Metrics Infrastructure

- [ ] 2.1 Create Meter provider.
- [ ] 2.2 Implement database command counters.
- [ ] 2.3 Implement database duration histograms.
- [ ] 2.4 Implement connection metrics.
- [ ] 2.5 Implement transaction metrics.
- [ ] 2.6 Implement SaveChanges metrics.
- [ ] 2.7 Implement materialization metrics.
- [ ] 2.8 Implement concurrency metrics.
- [ ] 2.9 Validate metric names and tags.
- [ ] 2.10 Create metrics unit tests.

## Phase 3: Command Interceptor

- [ ] 3.1 Implement DatabaseCommandInterceptor.
- [ ] 3.2 Implement reader interception.
- [ ] 3.3 Implement non-query interception.
- [ ] 3.4 Implement scalar interception.
- [ ] 3.5 Implement synchronous methods.
- [ ] 3.6 Implement asynchronous methods.
- [ ] 3.7 Implement command failure handling.
- [ ] 3.8 Implement command cancellation handling.
- [ ] 3.9 Implement timeout classification.
- [ ] 3.10 Implement slow query detection.
- [ ] 3.11 Implement query fingerprinting.
- [ ] 3.12 Implement reader lifecycle measurements.
- [ ] 3.13 Create command interceptor unit tests.

## Phase 4: Connection Interceptor

- [ ] 4.1 Implement DatabaseConnectionInterceptor.
- [ ] 4.2 Capture connection opening duration.
- [ ] 4.3 Capture connection failures.
- [ ] 4.4 Capture connection closing events.
- [ ] 4.5 Implement active EF-observed connection tracking.
- [ ] 4.6 Test sync and async paths.
- [ ] 4.7 Create connection interceptor tests.

## Phase 5: Transaction Interceptor

- [ ] 5.1 Implement DatabaseTransactionInterceptor.
- [ ] 5.2 Capture transaction start.
- [ ] 5.3 Capture transaction commit.
- [ ] 5.4 Capture transaction rollback.
- [ ] 5.5 Capture transaction duration.
- [ ] 5.6 Capture transaction failures.
- [ ] 5.7 Implement savepoint monitoring.
- [ ] 5.8 Create transaction interceptor tests.

## Phase 6: SaveChanges Interceptor

- [ ] 6.1 Implement DatabaseSaveChangesInterceptor.
- [ ] 6.2 Capture SaveChanges start time.
- [ ] 6.3 Count Added entities.
- [ ] 6.4 Count Modified entities.
- [ ] 6.5 Count Deleted entities.
- [ ] 6.6 Capture SaveChanges duration.
- [ ] 6.7 Handle failures and cancellations.
- [ ] 6.8 Handle concurrency conflicts.
- [ ] 6.9 Create SaveChanges interceptor tests.

## Phase 7: Advanced EF Core Diagnostics

- [ ] 7.1 Implement materialization interceptor.
- [ ] 7.2 Implement query expression interceptor.
- [ ] 7.3 Implement identity resolution interceptor.
- [ ] 7.4 Make advanced diagnostics independently configurable.
- [ ] 7.5 Create advanced interceptor tests.

## Phase 8: Distributed Tracing

- [ ] 8.1 Create ActivitySource.
- [ ] 8.2 Implement database command spans.
- [ ] 8.3 Implement connection spans where appropriate.
- [ ] 8.4 Implement transaction spans.
- [ ] 8.5 Propagate trace correlation.
- [ ] 8.6 Add standard database attributes.
- [ ] 8.7 Prevent duplicate spans.
- [ ] 8.8 Validate traces using an OpenTelemetry exporter.

## Phase 9: Structured Logging

- [ ] 9.1 Implement structured logging.
- [ ] 9.2 Implement slow query warning events.
- [ ] 9.3 Implement timeout logging.
- [ ] 9.4 Implement connection failure logging.
- [ ] 9.5 Implement transaction failure logging.
- [ ] 9.6 Implement configurable log levels.
- [ ] 9.7 Validate sensitive information filtering.

## Phase 10: API Integration

- [ ] 10.1 Integrate the observability library into the API.
- [ ] 10.2 Register all interceptors.
- [ ] 10.3 Configure DbContext integration.
- [ ] 10.4 Configure OpenTelemetry metrics.
- [ ] 10.5 Configure OpenTelemetry tracing.
- [ ] 10.6 Configure structured logging.
- [ ] 10.7 Validate multiple DbContext support.
- [ ] 10.8 Validate pooled DbContext support.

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
- [ ] 11.10 Test cancellation.
- [ ] 11.11 Test distributed trace correlation.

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
