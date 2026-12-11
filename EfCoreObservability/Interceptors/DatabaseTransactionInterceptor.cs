using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using EfCore.Observability.Abstractions;
using EfCore.Observability.Configuration;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.Interceptors;

/// <summary>
/// EF Core transaction interceptor that records transaction start, commit,
/// rollback, duration, failures, and savepoint events.
/// Registered as a singleton; per-transaction state is stored in a
/// <see cref="ConcurrentDictionary"/> keyed on the transaction id.
/// </summary>
public sealed class DatabaseTransactionInterceptor : DbTransactionInterceptor
{
    private readonly IDatabaseMetrics _metrics;
    private readonly IDatabaseTracing _tracing;
    private readonly IDatabaseTelemetryLogger _logger;
    private readonly IOptionsMonitor<EfCoreObservabilityOptions> _options;

    private readonly ConcurrentDictionary<Guid, TransactionState> _inFlight = new();

    public DatabaseTransactionInterceptor(
        IDatabaseMetrics metrics,
        IDatabaseTracing tracing,
        IDatabaseTelemetryLogger logger,
        IOptionsMonitor<EfCoreObservabilityOptions> options)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(tracing);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(options);

        _metrics = metrics;
        _tracing = tracing;
        _logger = logger;
        _options = options;
    }

    // =========================================================================
    // Transaction started
    // =========================================================================

    public override InterceptionResult<DbTransaction> TransactionStarting(
        DbConnection connection,
        TransactionStartingEventData eventData,
        InterceptionResult<DbTransaction> result)
    {
        OnStarting(eventData);
        return result;
    }

    public override ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
        DbConnection connection,
        TransactionStartingEventData eventData,
        InterceptionResult<DbTransaction> result,
        CancellationToken cancellationToken = default)
    {
        OnStarting(eventData);
        return ValueTask.FromResult(result);
    }

    public override DbTransaction TransactionStarted(
        DbConnection connection,
        TransactionEndEventData eventData,
        DbTransaction result)
    {
        OnStarted(eventData);
        return result;
    }

    public override ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection,
        TransactionEndEventData eventData,
        DbTransaction result,
        CancellationToken cancellationToken = default)
    {
        OnStarted(eventData);
        return ValueTask.FromResult(result);
    }

    // =========================================================================
    // Commit
    // =========================================================================

    public override InterceptionResult TransactionCommitting(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result) => result;

    public override void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData)
        => OnCommitted(eventData);

    public override Task TransactionCommittedAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        OnCommitted(eventData);
        return Task.CompletedTask;
    }

    // =========================================================================
    // Rollback
    // =========================================================================

    public override InterceptionResult TransactionRollingBack(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result) => result;

    public override void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData)
        => OnRolledBack(eventData);

    public override Task TransactionRolledBackAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        OnRolledBack(eventData);
        return Task.CompletedTask;
    }

    // =========================================================================
    // Failure
    // =========================================================================

    public override void TransactionFailed(DbTransaction transaction, TransactionErrorEventData eventData)
        => OnFailed(eventData);

    public override Task TransactionFailedAsync(
        DbTransaction transaction,
        TransactionErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        OnFailed(eventData);
        return Task.CompletedTask;
    }

    // =========================================================================
    // Savepoints (5.7)
    // =========================================================================

    public override InterceptionResult CreatingSavepoint(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result) => result;

    public override void CreatedSavepoint(
        DbTransaction transaction,
        TransactionEventData eventData)
    {
        // Savepoint created — currently observability records start/commit/rollback.
        // Future extension point for savepoint-specific metrics.
    }

    // =========================================================================
    // Core logic
    // =========================================================================

    private void OnStarting(TransactionStartingEventData eventData)
    {
        // Record the start before the transaction object exists.
        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableTransactionMetrics) return;

        var dbContextName = GetDbContextName(eventData);
        var activity = opts.EnableTracing
            ? _tracing.StartTransactionActivity(dbContextName)
            : null;

        _inFlight[eventData.TransactionId] = new TransactionState(
            Stopwatch.StartNew(),
            activity,
            dbContextName);
    }

    private void OnStarted(TransactionEndEventData eventData)
    {
        // The transaction object is now available; metrics are deferred to commit/rollback.
        if (!_inFlight.ContainsKey(eventData.TransactionId)) return;

        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableTransactionMetrics) return;

        _metrics.RecordTransactionStarted(_inFlight[eventData.TransactionId].DbContextName);
    }

    private void OnCommitted(TransactionEndEventData eventData)
    {
        if (!_inFlight.TryRemove(eventData.TransactionId, out var state)) return;

        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableTransactionMetrics) return;

        var elapsed = state.Stopwatch.Elapsed.TotalMilliseconds;
        _metrics.RecordTransactionCommitted(state.DbContextName, elapsed);
        _tracing.CompleteActivity(state.Activity, "committed", elapsed);
    }

    private void OnRolledBack(TransactionEndEventData eventData)
    {
        if (!_inFlight.TryRemove(eventData.TransactionId, out var state)) return;

        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableTransactionMetrics) return;

        var elapsed = state.Stopwatch.Elapsed.TotalMilliseconds;
        _metrics.RecordTransactionRolledBack(state.DbContextName, elapsed);
        _tracing.CompleteActivity(state.Activity, "rolled_back", elapsed);
    }

    private void OnFailed(TransactionErrorEventData eventData)
    {
        _inFlight.TryRemove(eventData.TransactionId, out var state);

        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableTransactionMetrics) return;

        var dbContextName = state?.DbContextName ?? GetDbContextName(eventData);
        var operation = eventData.Action ?? "Unknown";

        _logger.LogTransactionFailure(dbContextName, operation, eventData.Exception);

        if (state is not null)
        {
            _tracing.RecordException(state.Activity, eventData.Exception);
            _tracing.CompleteActivity(state.Activity, "error");
        }
    }

    // =========================================================================
    // Helpers
    // =========================================================================

    private static string GetDbContextName(TransactionEventData eventData)
    {
        var contextType = eventData.Context?.GetType();
        return contextType?.Name ?? "Unknown";
    }

    private static string GetDbContextName(TransactionStartingEventData eventData)
    {
        var contextType = eventData.Context?.GetType();
        return contextType?.Name ?? "Unknown";
    }

    private sealed record TransactionState(
        Stopwatch Stopwatch,
        Activity? Activity,
        string DbContextName);
}
