//var builder = DistributedApplication.CreateBuilder(args);

//builder.AddProject<Projects.Core_API_Clean_AdditionalService>("core-api-clean-additionalservice");

//builder.Build().Run();


var builder = DistributedApplication.CreateBuilder(args);

var apiService = builder.AddDotnetProject("apiservice", "../CoreAPICleanAdditionalService/Core.API.Clean.AdditionalService.csproj")
    .WithHttpHealthCheck("/health");

//builder.AddDotnetProject("webfrontend", "../AspireApp1.Web/AspireApp1.Web.csproj")
//    .WithExternalHttpEndpoints()
//    .WithHttpHealthCheck("/health")
//    .WithReference(apiService)
//    .WaitFor(apiService);

builder.Build().Run();
