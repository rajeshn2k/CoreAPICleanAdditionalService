using EfCore.Observability.Configuration;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.Interceptors;

/// <summary>
/// Optional EF Core identity-resolution interceptor.
/// Enable via <see cref="EfCoreObservabilityOptions.EnableIdentityResolutionDiagnostics"/>.
/// </summary>
public sealed class DatabaseIdentityResolutionInterceptor : IIdentityResolutionInterceptor
{
    private readonly IOptionsMonitor<EfCoreObservabilityOptions> _options;

    public DatabaseIdentityResolutionInterceptor(IOptionsMonitor<EfCoreObservabilityOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
    }

    /// <inheritdoc/>
    public void UpdateTrackedInstance(
        IdentityResolutionInterceptionData interceptionData,
        EntityEntry existingEntry,
        object newEntity)
    {
        // Identity resolution diagnostic point.
        // Does not modify the tracked entity; purely observational.
    }
}
