
# Project Structure and Coding Standards

## Existing Application

The existing MVC project must remain the
primary application.

Preserve its current folder structure.

Do not move existing controllers, views,
models or services without a documented need.

## New Projects

Create:

1. YourExisting.ServiceDefaults
2. YourExisting.AppHost

Use the existing solution naming convention.

## ServiceDefaults Structure

YourExisting.ServiceDefaults/
    Extensions.cs
    YourExisting.ServiceDefaults.csproj

Extensions.cs must contain reusable
OpenTelemetry configuration.

Separate tracing, metrics and exporter
configuration into clearly identifiable
methods where appropriate.

## AppHost Structure

YourExisting.AppHost/
    Program.cs
    YourExisting.AppHost.csproj
    appsettings.json (only if required)

Keep orchestration configuration inside
the AppHost project.

## Coding Standards

- Use asynchronous programming.
- Use dependency injection.
- Follow SOLID principles.
- Use strongly typed configuration where
  appropriate.
- Avoid duplicated configuration.
- Use meaningful resource names.
- Use nullable reference types.
- Use structured logging.
- Follow .NET 10 conventions.

## Change Management

Before modifying an existing file:

1. Inspect its current implementation.
2. Understand existing dependencies.
3. Identify potential behavior changes.
4. Make the smallest required modification.
5. Preserve existing functionality.

Do not overwrite existing configurations
without understanding their purpose.
