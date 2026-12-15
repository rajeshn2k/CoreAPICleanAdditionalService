namespace Core.API.Clean.AdditionalService.Middleware
{
    using Serilog;
    using Serilog.Events;
    using System.Security.Claims;

    /// <summary>
    /// SerilogRequestLoggingMiddlewareExtensions - 
    /// is an extension methods for registering existing UseSerilogRequestLogging middleware
    /// 
    /// UseSerilogRequestLogging() middleware is already capturing HTTP request-level information, including:
    /// 
    /// HTTP method(GET, POST, PUT, DELETE).
    /// Request path.
    /// HTTP response status code.
    /// Total HTTP request execution time.
    /// Authenticated user information.
    /// Client IP and User-Agent.
    /// </summary>
    public static class SerilogRequestLoggingMiddlewareExtensions
    {
        public static IApplicationBuilder UseCustomSerilogRequestLogging(
            this IApplicationBuilder app)
        {
            app.UseSerilogRequestLogging(options =>
            {
                // Customize the request log message
                options.MessageTemplate =
                    "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";

                // Determine log level based on response
                options.GetLevel = (httpContext, elapsed, exception) =>
                {
                    if (exception != null ||
                        httpContext.Response.StatusCode >= 500)
                        return LogEventLevel.Error;

                    if (httpContext.Response.StatusCode >= 400)
                        return LogEventLevel.Warning;

                    return LogEventLevel.Information;
                };

                // Add additional request properties
                options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
                {
                    diagnosticContext.Set(
                        "Host",
                        httpContext.Request.Host.Value);

                    diagnosticContext.Set(
                        "Scheme",
                        httpContext.Request.Scheme);

                    diagnosticContext.Set(
                        "ClientIP",
                        httpContext.Connection.RemoteIpAddress?.ToString());

                    diagnosticContext.Set(
                        "UserAgent",
                        httpContext.Request.Headers.UserAgent.ToString());

                    diagnosticContext.Set(
                        "RequestId",
                        httpContext.TraceIdentifier);

                    diagnosticContext.Set(
                        "UserId",
                        httpContext.User.FindFirst(
                            ClaimTypes.NameIdentifier)?.Value ?? "Anonymous");

                    diagnosticContext.Set(
                        "IsAuthenticated",
                        httpContext.User.Identity?.IsAuthenticated ?? false);

                    diagnosticContext.Set(
                        "Endpoint",
                        httpContext.GetEndpoint()?.DisplayName);
                };
            });

            return app;
        }
    }
}
