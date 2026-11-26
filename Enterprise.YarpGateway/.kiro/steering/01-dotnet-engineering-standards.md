---
inclusion: always
---
# .NET engineering standards

- Target .NET 10 (`net10.0`) and current supported ASP.NET Core APIs.
- Use nullable reference types, implicit usings, analyzers and warnings-as-errors where practical.
- Use dependency injection and options pattern with startup validation for required configuration.
- Keep `Program.cs` composition-focused. Put non-trivial registration in focused extension methods.
- Prefer framework/YARP capabilities over custom proxy implementations.
- Use async APIs end-to-end; pass `CancellationToken` through application-owned async operations.
- Do not block async execution with `.Result`, `.Wait()` or `GetAwaiter().GetResult()`.
- Use `IHttpClientFactory` for any gateway-owned outbound HTTP clients. Do not create unmanaged `HttpClient` instances.
- Use structured `ILogger` templates; never log bearer tokens, API keys, secrets, or full sensitive payloads.
- Use `ProblemDetails` for gateway-owned errors. Do not rewrite downstream response bodies.
- Configuration must be environment-driven. No secrets in source control or appsettings committed to the repository.
- Add XML/API documentation where it improves maintainability; keep public types minimal.
- Use options validation and fail fast for invalid production configuration.
- Use `dotnet format` and tests before declaring a task complete.
