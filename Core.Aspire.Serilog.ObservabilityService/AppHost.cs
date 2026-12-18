var builder = DistributedApplication.CreateBuilder(args);

// Register the existing API as an Aspire project resource using the path-based API
// (AddProject<T> is obsolete in Aspire 17; AddDotnetProject is the supported replacement).
// Aspire will automatically inject OTEL_EXPORTER_OTLP_ENDPOINT and related
// environment variables so the API exports to the local Aspire Dashboard.
var apiService = builder.AddDotnetProject(
        "core-api-clean-additionalservice",
        "../CoreAPICleanAdditionalService/Core.API.Clean.AdditionalService.csproj")
    .WithHttpHealthCheck("/health");

builder.Build().Run();
