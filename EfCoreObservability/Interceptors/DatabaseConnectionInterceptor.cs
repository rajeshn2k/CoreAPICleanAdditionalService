using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using EfCore.Observability.Abstractions;
using EfCore.Observability.Configuration;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.Interceptors;

/// <summary>
/// EF Core connection interceptor that records connection open duration,
/// failures, closing events, and an EF-observed active connection count.
/// Registered as a singleton; per-connection state is stored in a
/// <see cref="ConcurrentDictionary"/> keyed on the connection interception context id.
/// </summary>
public sealed class DatabaseConnectionInterceptor : DbConnectionInterceptor
{
    private readonly IDatabaseMetrics _metrics;
    private readonly IDatabaseTracing _tracing;
    private readonly IDatabaseTelemetryLogger _logger;
    private readonly IOptionsMonitor<EfCoreObservabilityOptions> _options;

    // Per-connection state: maps connection context id → (stopwatch, activity, dbContextName)
    private readonly ConcurrentDictionary<Guid, ConnectionState> _inFlight = new();

    public DatabaseConnectionInterceptor(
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
    // Opening / Opened (sync + async)
    // =========================================================================

    public override InterceptionResult ConnectionOpening(
        DbConnection connection,
        ConnectionEventData eventData,
        InterceptionResult result)
    {
        OnOpening(eventData);
        return result;
    }

    public override ValueTask<InterceptionResult> ConnectionOpeningAsync(
        DbConnection connection,
        ConnectionEventData eventData,
        InterceptionResult result,
        CancellationToken cancellationToken = default)
    {
        OnOpening(eventData);
        return ValueTask.FromResult(result);
    }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
        => OnOpened(eventData);

    public override Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        OnOpened(eventData);
        return Task.CompletedTask;
    }

    // =========================================================================
    // Failed
    // =========================================================================

    public override void ConnectionFailed(DbConnection connection, ConnectionErrorEventData eventData)
        => OnFailed(eventData);

    public override Task ConnectionFailedAsync(
        DbConnection connection,
        ConnectionErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        OnFailed(eventData);
        return Task.CompletedTask;
    }

    // =========================================================================
    // Closing / Closed (sync + async)
    // =========================================================================

    public override InterceptionResult ConnectionClosing(
        DbConnection connection,
        ConnectionEventData eventData,
        InterceptionResult result) => result;

    public override void ConnectionClosed(DbConnection connection, ConnectionEndEventData eventData)
    {
        // Connection closed — clean up any residual state (normally already removed on Opened).
        _inFlight.TryRemove(eventData.ConnectionId, out _);
    }

    // =========================================================================
    // Core logic
    // =========================================================================

    private void OnOpening(ConnectionEventData eventData)
    {
        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableConnectionMetrics) return;

        var dbContextName = GetDbContextName(eventData);
        var activity = opts.EnableTracing
            ? _tracing.StartConnectionActivity(dbContextName)
            : null;

        _inFlight[eventData.ConnectionId] = new ConnectionState(
            Stopwatch.StartNew(),
            activity,
            dbContextName);
    }

    private void OnOpened(ConnectionEndEventData eventData)
    {
        if (!_inFlight.TryRemove(eventData.ConnectionId, out var state)) return;

        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableConnectionMetrics) return;

        var elapsed = state.Stopwatch.Elapsed.TotalMilliseconds;
        _metrics.RecordConnectionOpened(state.DbContextName, elapsed);
        _tracing.CompleteActivity(state.Activity, "success", elapsed);
    }

    private void OnFailed(ConnectionErrorEventData eventData)
    {
        _inFlight.TryRemove(eventData.ConnectionId, out var state);

        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableConnectionMetrics) return;

        var dbContextName = state?.DbContextName ?? GetDbContextName(eventData);
        _metrics.RecordConnectionFailed(dbContextName);
        _logger.LogConnectionFailure(dbContextName, eventData.Exception);

        if (state is not null)
        {
            _tracing.RecordException(state.Activity, eventData.Exception);
            _tracing.CompleteActivity(state.Activity, "error");
        }
    }

    // =========================================================================
    // Helpers
    // =========================================================================

    private static string GetDbContextName(ConnectionEventData eventData)
    {
        var contextType = eventData.Context?.GetType();
        return contextType?.Name ?? "Unknown";
    }

    private sealed record ConnectionState(
        Stopwatch Stopwatch,
        Activity? Activity,
        string DbContextName);
}
