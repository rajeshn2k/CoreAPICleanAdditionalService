using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using EfCore.Observability.Abstractions;
using EfCore.Observability.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.Interceptors;

/// <summary>
/// EF Core SaveChanges interceptor.
/// Captures duration, entity state counts, outcome (success / failed / cancelled),
/// and optimistic concurrency conflicts.
/// Registered as a singleton; per-operation state is stored in a
/// <see cref="ConditionalWeakTable{TKey,TValue}"/> keyed on the DbContext instance
/// so it is naturally scoped to each context lifetime and never leaks.
/// </summary>
public sealed class DatabaseSaveChangesInterceptor : SaveChangesInterceptor
{
    private readonly IDatabaseMetrics _metrics;
    private readonly IDatabaseTelemetryLogger _logger;
    private readonly IDbErrorClassifier _classifier;
    private readonly IOptionsMonitor<EfCoreObservabilityOptions> _options;

    // ConditionalWeakTable is thread-safe and auto-cleans when the DbContext is GC'd.
    private readonly ConditionalWeakTable<DbContext, SaveChangesState> _inFlight = new();

    public DatabaseSaveChangesInterceptor(
        IDatabaseMetrics metrics,
        IDatabaseTelemetryLogger logger,
        IDbErrorClassifier classifier,
        IOptionsMonitor<EfCoreObservabilityOptions> options)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(classifier);
        ArgumentNullException.ThrowIfNull(options);

        _metrics = metrics;
        _logger = logger;
        _classifier = classifier;
        _options = options;
    }

    // =========================================================================
    // SavingChanges
    // =========================================================================

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        OnSaving(eventData);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        OnSaving(eventData);
        return ValueTask.FromResult(result);
    }

    // =========================================================================
    // SavedChanges
    // =========================================================================

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        OnSaved(eventData);
        return result;
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        OnSaved(eventData);
        return ValueTask.FromResult(result);
    }

    // =========================================================================
    // SaveChangesFailed
    // =========================================================================

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
        => OnFailed(eventData);

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        OnFailed(eventData);
        return Task.CompletedTask;
    }

    // =========================================================================
    // Core logic
    // =========================================================================

    private void OnSaving(DbContextEventData eventData)
    {
        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableSaveChangesMetrics) return;
        if (eventData.Context is null) return;

        var ctx = eventData.Context;
        var dbContextName = ctx.GetType().Name;

        // Snapshot entity state counts before SaveChanges executes.
        var entries = ctx.ChangeTracker.Entries();
        int added = 0, modified = 0, deleted = 0;
        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:    added++;    break;
                case EntityState.Modified: modified++; break;
                case EntityState.Deleted:  deleted++;  break;
            }
        }

        // AddOrUpdate — for pooled DbContexts a previous SaveChanges may still be tracked.
        _inFlight.AddOrUpdate(ctx,
            new SaveChangesState(Stopwatch.StartNew(), dbContextName, added, modified, deleted));
    }

    private void OnSaved(SaveChangesCompletedEventData eventData)
    {
        if (eventData.Context is null) return;
        if (!_inFlight.TryGetValue(eventData.Context, out var state)) return;
        _inFlight.Remove(eventData.Context);

        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableSaveChangesMetrics) return;

        var elapsed = state.Stopwatch.Elapsed.TotalMilliseconds;
        _metrics.RecordSaveChanges(
            state.DbContextName, elapsed, "success",
            state.AddedCount, state.ModifiedCount, state.DeletedCount);
    }

    private void OnFailed(DbContextErrorEventData eventData)
    {
        SaveChangesState? state = null;
        if (eventData.Context is not null)
        {
            _inFlight.TryGetValue(eventData.Context, out state);
            _inFlight.Remove(eventData.Context);
        }

        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableSaveChangesMetrics) return;

        var dbContextName = state?.DbContextName
            ?? eventData.Context?.GetType().Name
            ?? "Unknown";

        var exception = eventData.Exception;

        // Cancellation
        if (exception is OperationCanceledException)
        {
            var elapsed = state?.Stopwatch.Elapsed.TotalMilliseconds ?? 0;
            _metrics.RecordSaveChanges(dbContextName, elapsed, "cancelled",
                state?.AddedCount ?? 0, state?.ModifiedCount ?? 0, state?.DeletedCount ?? 0);
            return;
        }

        // Concurrency conflict
        if (exception is DbUpdateConcurrencyException)
        {
            _metrics.RecordConcurrencyConflict(dbContextName);
        }

        var errorType = _classifier.Classify(exception);
        var failedElapsed = state?.Stopwatch.Elapsed.TotalMilliseconds ?? 0;
        _metrics.RecordSaveChanges(dbContextName, failedElapsed, "failed",
            state?.AddedCount ?? 0, state?.ModifiedCount ?? 0, state?.DeletedCount ?? 0);
        _logger.LogSaveChangesFailure(dbContextName, errorType, exception);
    }

    // =========================================================================
    // Per-operation state bag
    // =========================================================================

    private sealed record SaveChangesState(
        Stopwatch Stopwatch,
        string DbContextName,
        int AddedCount,
        int ModifiedCount,
        int DeletedCount);
}
