var builder = DistributedApplication.CreateBuilder(args);

// The API is started independently, not managed by this AppHost.
// OTEL_EXPORTER_OTLP_ENDPOINT is configured directly in the API's launchSettings.json
// so it exports to the Aspire Dashboard running here.
// ASPIRE_DASHBOARD_UNSECURED_ALLOW_ANONYMOUS=true (set in this project's launchSettings.json)
// allows the API to push telemetry without an Aspire-injected API key.

builder.Build().Run();
