using Serilog.Context;
using System.Security.Claims;

namespace Core.API.Clean.AdditionalService
{
    /// <summary>
    /// Middleware to handle correlation ID for request tracking and debugging
    /// </summary>
    public class CorrelationIdMiddleware
    {
        private readonly RequestDelegate _next;
        private const string CorrelationIdHeader = "X-Correlation-ID";
        private const string CorrelationIdItemKey = "CorrelationId";

        public CorrelationIdMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Check if correlation ID is already present in headers
            var correlationId = context.Request.Headers[CorrelationIdHeader].FirstOrDefault();

            // If not present, generate a new one
            if (string.IsNullOrWhiteSpace(correlationId) || correlationId.Length > 128)
            {
                correlationId = Guid.NewGuid().ToString();
            }

            // Store correlation ID in HttpContext items for later use
            context.Items[CorrelationIdItemKey] = correlationId;

            var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "Anonymous";

            using (LogContext.PushProperty("CorrelationId", correlationId))
            //Add more information + CorrelationId for observability
            using (LogContext.PushProperty("UserId", userId))
            using (LogContext.PushProperty("RequestPath", context.Request.Path))
            using (LogContext.PushProperty("RequestMethod", context.Request.Method))
            {
                context.Response.OnStarting(() =>
                {
                    // When a response is rendered X-Correlation-ID also rendered as reference
                    // Add correlation ID to response headers
                    context.Response.Headers[CorrelationIdHeader] = correlationId;
                    return Task.CompletedTask;
                });

                await _next(context);
            }
        }
    }

    /// <summary>
    /// Extension methods for registering CorrelationIdMiddleware
    /// </summary>
    public static class CorrelationIdMiddlewareExtensions
    {
        public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<CorrelationIdMiddleware>();
        }
    }
}