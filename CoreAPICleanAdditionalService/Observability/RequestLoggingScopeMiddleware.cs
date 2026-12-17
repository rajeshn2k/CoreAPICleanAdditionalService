namespace Core.API.Clean.AdditionalService
{
    using System.Security.Claims;
    public sealed class RequestLoggingScopeMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingScopeMiddleware> _logger;
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;
        public RequestLoggingScopeMiddleware(
            RequestDelegate next,
            ILogger<RequestLoggingScopeMiddleware> logger,
            IConfiguration configuration,
            IWebHostEnvironment environment)
        {
            _next = next;
            _logger = logger;
            _configuration = configuration;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Retrieve Correlation ID
            var correlationId =
                context.Items["CorrelationId"]?.ToString()
                ?? "Unknown";

            //Important: This middleware should run after authentication middleware, so that the User ID is available.
            var userId =
                context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? context.User.FindFirst("sub")?.Value
                ?? "Anonymous";

            var application =
                _configuration["Application:Name"]
                ?? "UnknownApplication";

            var scopeProperties =
                new Dictionary<string, object>
                {
                    ["Application"] = application,
                    ["EnvironmentName"] = _environment.EnvironmentName,
                    ["CorrelationId"] = correlationId,
                    ["UserId"] = userId
                };

            using (_logger.BeginScope(scopeProperties))
            {
                _logger.LogInformation(
                    "HTTP {Method} {Path} started.",
                    context.Request.Method,
                    context.Request.Path);

                await _next(context);

                _logger.LogInformation(
                    "HTTP {Method} {Path} completed with status code {StatusCode}.",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode);
            }
        }
    }

}
