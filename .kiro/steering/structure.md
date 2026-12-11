
# Project Structure Steering

## Architectural Boundaries

Observability must remain independent of business logic.

### Abstractions
Contains telemetry contracts and interfaces.

### Metrics
Contains Meter and metric instrument implementations.

### Tracing
Contains ActivitySource and Activity instrumentation.

### Logging
Contains structured telemetry logging.

### Interceptors
Contains EF Core interception implementations.

### Configuration
Contains options, thresholds and configuration validation.

### DependencyInjection
Contains service registration extensions.

### Diagnostics
Contains diagnostic helpers and health/diagnostic integrations.

## Dependency Rules

- Interceptors depend on telemetry abstractions.
- Metrics implementations own metric instruments.
- Tracing implementations own ActivitySource.
- DI configures and registers all components.
- API projects consume registration extensions.
- No dependency on controllers or business services.
- No direct dependency on dashboard products.
