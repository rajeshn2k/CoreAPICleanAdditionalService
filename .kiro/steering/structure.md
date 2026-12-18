# Repository Structure Steering

## Existing repository is authoritative
Before implementation, inspect the solution and identify:
- Solution and API project paths.
- API entry point and hosting pattern.
- Serilog bootstrap/configuration and all current sinks.
- `appsettings*.json` conventions and environment variable overrides.
- EF Core DbContext registration and SQL Server provider.
- Existing health checks, middleware ordering, authentication, and dependency injection.
- Existing tests and CI/build commands.

Do not rename or move existing projects.

## Expected additions
Use repository naming conventions. The expected conceptual additions are:
- A ServiceDefaults class library project for shared Aspire/OpenTelemetry defaults.
- An Aspire AppHost project for local orchestration.
- A project reference from the existing API to ServiceDefaults.
- A Kiro spec folder containing requirements, design, and tasks.

## Boundaries
- ServiceDefaults contains only cross-cutting service defaults such as telemetry, health checks, and service discovery. Do not put domain models, repositories, business services, or application contracts there.
- AppHost contains orchestration declarations, not API business logic or production secrets.
- The API remains the owner of application behavior and Serilog configuration.
- Tests should be placed in the existing test projects or in a new test project only if no suitable test project exists.

## Naming
Derive project names, namespaces, root namespaces, and solution file names from the repository. Do not use placeholder names in committed source code.
