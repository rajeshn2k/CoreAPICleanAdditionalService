using System.Runtime.CompilerServices;
using EfCore.Observability.Abstractions;
using EfCore.Observability.Configuration;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.Interceptors;

/// <summary>
/// EF Core materialization interceptor.
/// Records entity instance counts and optionally per-instance materialization duration.
/// Per-entity timing state is tracked via <see cref="ConditionalWeakTable{TKey,TValue}"/>
/// so it is automatically reclaimed when the entity instance is GC'd.
/// </summary>
public sealed class DatabaseMaterializationInterceptor : IMaterializationInterceptor
{
    private readonly IDatabaseMetrics _metrics;
    private readonly IOptionsMonitor<EfCoreObservabilityOptions> _options;

    // ConditionalWeakTable is thread-safe and holds timing state without
    // preventing GC of the materialized entity instance.
    private readonly ConditionalWeakTable<object, MaterializationState> _pendingTiming = new();

    public DatabaseMaterializationInterceptor(
        IDatabaseMetrics metrics,
        IOptionsMonitor<EfCoreObservabilityOptions> options)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(options);

        _metrics = metrics;
        _options = options;
    }

    // =========================================================================
    // IMaterializationInterceptor
    // =========================================================================

    public InterceptionResult<object> CreatingInstance(
        MaterializationInterceptionData materializationData,
        InterceptionResult<object> result)
    {
        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableMaterializationMetrics) return result;
        if (!opts.EnableDetailedMaterializationTiming) return result;

        // We cannot attach state before the instance exists; timing starts after creation.
        return result;
    }

    public object CreatedInstance(
        MaterializationInterceptionData materializationData,
        object instance)
    {
        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableMaterializationMetrics) return instance;

        var entityTypeName = GetEntityTypeName(materializationData.EntityType);
        var dbContextName = materializationData.Context.GetType().Name;

        if (opts.EnableDetailedMaterializationTiming)
        {
            // Record a start timestamp for this specific instance.
            _pendingTiming.AddOrUpdate(instance,
                new MaterializationState(System.Diagnostics.Stopwatch.StartNew(), dbContextName, entityTypeName));
        }
        else
        {
            // Count-only mode: record immediately.
            _metrics.RecordEntityMaterialized(dbContextName, entityTypeName, 1, null);
        }

        return instance;
    }

    public InterceptionResult InitializingInstance(
        MaterializationInterceptionData materializationData,
        object instance,
        InterceptionResult result) => result;

    public object InitializedInstance(
        MaterializationInterceptionData materializationData,
        object instance)
    {
        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableMaterializationMetrics) return instance;
        if (!opts.EnableDetailedMaterializationTiming) return instance;

        if (_pendingTiming.TryGetValue(instance, out var state))
        {
            _pendingTiming.Remove(instance);
            var elapsed = state.Stopwatch.Elapsed.TotalMilliseconds;
            _metrics.RecordEntityMaterialized(state.DbContextName, state.EntityTypeName, 1, elapsed);
        }

        return instance;
    }

    // =========================================================================
    // Helpers
    // =========================================================================

    private static string GetEntityTypeName(IEntityType entityType)
        => entityType.ClrType?.Name ?? entityType.Name;

    private sealed record MaterializationState(
        System.Diagnostics.Stopwatch Stopwatch,
        string DbContextName,
        string EntityTypeName);
}
