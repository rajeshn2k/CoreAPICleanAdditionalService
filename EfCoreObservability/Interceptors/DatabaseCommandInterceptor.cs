using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using System.Text.RegularExpressions;
using EfCore.Observability.Abstractions;
using EfCore.Observability.Configuration;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.Interceptors;

/// <summary>
/// EF Core command interceptor that records execution metrics, distributed traces,
/// structured logs, slow query detection, and query fingerprinting.
/// Registered as a singleton; all state stored per-command uses <see cref="ConcurrentDictionary"/>
/// keyed on the command interception context id.
/// </summary>
public sealed class DatabaseCommandInterceptor : DbCommandInterceptor
{
    private readonly IDatabaseMetrics _metrics;
    private readonly IDatabaseTracing _tracing;
    private readonly IDatabaseTelemetryLogger _logger;
    private readonly IDbErrorClassifier _classifier;
    private readonly IOptionsMonitor<EfCoreObservabilityOptions> _options;

    // Per-command state: maps interception-context id → (stopwatch, activity, dbContextName, commandType)
    private readonly ConcurrentDictionary<Guid, CommandState> _inFlight = new();

    public DatabaseCommandInterceptor(
        IDatabaseMetrics metrics,
        IDatabaseTracing tracing,
        IDatabaseTelemetryLogger logger,
        IDbErrorClassifier classifier,
        IOptionsMonitor<EfCoreObservabilityOptions> options)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(tracing);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(classifier);
        ArgumentNullException.ThrowIfNull(options);

        _metrics = metrics;
        _tracing = tracing;
        _logger = logger;
        _classifier = classifier;
        _options = options;
    }

    // =========================================================================
    // ReaderExecuting
    // =========================================================================

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        OnExecuting(command, eventData, "Reader");
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        OnExecuting(command, eventData, "Reader");
        return ValueTask.FromResult(result);
    }

    public override DbDataReader ReaderExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result)
    {
        OnExecuted(eventData, "Reader");
        return result;
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        OnExecuted(eventData, "Reader");
        return ValueTask.FromResult(result);
    }

    // =========================================================================
    // NonQueryExecuting
    // =========================================================================

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result)
    {
        OnExecuting(command, eventData, "NonQuery");
        return result;
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        OnExecuting(command, eventData, "NonQuery");
        return ValueTask.FromResult(result);
    }

    public override int NonQueryExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result)
    {
        OnExecuted(eventData, "NonQuery");
        return result;
    }

    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        OnExecuted(eventData, "NonQuery");
        return ValueTask.FromResult(result);
    }

    // =========================================================================
    // ScalarExecuting
    // =========================================================================

#pragma warning disable CS8609 // Nullability mismatch with overridden member (base uses object? without nullable context)
    public override InterceptionResult<object?> ScalarExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object?> result)
    {
        OnExecuting(command, eventData, "Scalar");
        return result;
    }

    public override ValueTask<InterceptionResult<object?>> ScalarExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object?> result,
        CancellationToken cancellationToken = default)
    {
        OnExecuting(command, eventData, "Scalar");
        return ValueTask.FromResult(result);
    }

    public override object? ScalarExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result)
    {
        OnExecuted(eventData, "Scalar");
        return result;
    }

    public override ValueTask<object?> ScalarExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result,
        CancellationToken cancellationToken = default)
    {
        OnExecuted(eventData, "Scalar");
        return ValueTask.FromResult(result);
    }
#pragma warning restore CS8609

    // =========================================================================
    // Failure
    // =========================================================================

    public override void CommandFailed(DbCommand command, CommandErrorEventData eventData)
        => OnFailed(command, eventData);

    public override Task CommandFailedAsync(
        DbCommand command,
        CommandErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        OnFailed(command, eventData);
        return Task.CompletedTask;
    }

    // =========================================================================
    // Cancellation
    // =========================================================================

    public override void CommandCanceled(DbCommand command, CommandEndEventData eventData)
        => OnCancelled(eventData);

    public override Task CommandCanceledAsync(
        DbCommand command,
        CommandEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        OnCancelled(eventData);
        return Task.CompletedTask;
    }

    // =========================================================================
    // Core logic
    // =========================================================================

    private void OnExecuting(DbCommand command, CommandEventData eventData, string commandType)
    {
        var opts = _options.CurrentValue;
        if (!opts.Enabled) return;

        var dbContextName = GetDbContextName(eventData);
        var activity = opts.EnableTracing
            ? _tracing.StartCommandActivity(dbContextName, commandType, "db.query")
            : null;

        _inFlight[eventData.CommandId] = new CommandState(
            Stopwatch.StartNew(),
            activity,
            dbContextName,
            commandType,
            command.CommandText);
    }

    private void OnExecuted(CommandExecutedEventData eventData, string commandType)
    {
        if (!_inFlight.TryRemove(eventData.CommandId, out var state)) return;

        var opts = _options.CurrentValue;
        if (!opts.Enabled) return;

        var elapsed = state.Stopwatch.Elapsed.TotalMilliseconds;

        _metrics.RecordCommandExecuted(state.DbContextName, commandType, elapsed);
        CheckSlowQuery(state, commandType, elapsed, opts);
        _tracing.CompleteActivity(state.Activity, "success", elapsed);
    }

    private void OnFailed(DbCommand command, CommandErrorEventData eventData)
    {
        if (!_inFlight.TryRemove(eventData.CommandId, out var state)) return;

        var opts = _options.CurrentValue;
        if (!opts.Enabled) return;

        var exception = eventData.Exception;

        // Distinguish timeout from cancellation
        if (exception is OperationCanceledException)
        {
            _metrics.RecordCommandCancelled(state.DbContextName, state.CommandType);
            _tracing.CompleteActivity(state.Activity, "cancelled");
            return;
        }

        var errorType = _classifier.Classify(exception);

        _metrics.RecordCommandFailed(state.DbContextName, state.CommandType, errorType);
        _logger.LogCommandFailure(state.DbContextName, state.CommandType, errorType, exception);
        _tracing.RecordException(state.Activity, exception);
        _tracing.CompleteActivity(state.Activity, "error");
    }

    private void OnCancelled(CommandEndEventData eventData)
    {
        if (!_inFlight.TryRemove(eventData.CommandId, out var state)) return;

        var opts = _options.CurrentValue;
        if (!opts.Enabled) return;

        _metrics.RecordCommandCancelled(state.DbContextName, state.CommandType);
        _tracing.CompleteActivity(state.Activity, "cancelled");
    }

    private void CheckSlowQuery(CommandState state, string commandType, double elapsedMs, EfCoreObservabilityOptions opts)
    {
        string? severity = null;
        if (elapsedMs >= opts.CriticalQueryThresholdMs)
            severity = "Critical";
        else if (elapsedMs >= opts.SlowQueryThresholdMs)
            severity = "Warning";

        if (severity is null) return;

        var fingerprint = opts.EnableQueryFingerprints && opts.CaptureSqlText
            ? BuildFingerprint(state.SqlText, opts.MaxQueryFingerprintLengthChars)
            : null;

        _metrics.RecordSlowCommand(state.DbContextName, commandType, elapsedMs, severity);
        _logger.LogSlowCommand(state.DbContextName, commandType, elapsedMs, severity, fingerprint);
    }

    // =========================================================================
    // Query fingerprinting (3.11)
    // =========================================================================

    // Whitespace normalisation pattern — compiled once.
    private static readonly Regex _whitespaceRegex =
        new(@"\s+", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    internal static string BuildFingerprint(string? sql, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(sql)) return string.Empty;

        // Normalise whitespace only. Parameter values are already placeholders in EF-generated SQL.
        var normalised = _whitespaceRegex.Replace(sql.Trim(), " ");

        return normalised.Length > maxLength
            ? normalised[..maxLength]
            : normalised;
    }

    // =========================================================================
    // Helpers
    // =========================================================================

    private static string GetDbContextName(CommandEventData eventData)
    {
        var contextType = eventData.Context?.GetType();
        return contextType?.Name ?? "Unknown";
    }

    // =========================================================================
    // Per-command state bag
    // =========================================================================

    private sealed record CommandState(
        Stopwatch Stopwatch,
        Activity? Activity,
        string DbContextName,
        string CommandType,
        string? SqlText);
}
