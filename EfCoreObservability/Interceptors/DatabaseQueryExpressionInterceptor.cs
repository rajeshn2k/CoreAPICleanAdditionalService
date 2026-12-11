using System.Linq.Expressions;
using EfCore.Observability.Configuration;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.Interceptors;

/// <summary>
/// Optional EF Core query-expression interceptor (fires on query plan cache miss).
/// Captures the interception event without modifying query behavior.
/// Enable via <see cref="EfCoreObservabilityOptions.EnableQueryExpressionDiagnostics"/>.
/// </summary>
public sealed class DatabaseQueryExpressionInterceptor : IQueryExpressionInterceptor
{
    private readonly IOptionsMonitor<EfCoreObservabilityOptions> _options;

    public DatabaseQueryExpressionInterceptor(IOptionsMonitor<EfCoreObservabilityOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
    }

    /// <inheritdoc/>
    public Expression QueryCompilationStarting(Expression queryExpression, QueryExpressionEventData eventData)
    {
        // Interception point for query compilation diagnostics (plan cache miss).
        // Returns the expression unchanged — this interceptor never modifies queries.
        return queryExpression;
    }
}
