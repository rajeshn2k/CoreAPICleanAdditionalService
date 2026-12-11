using EfCore.Observability.Abstractions;
using EfCore.Observability.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.Logging;

/// <summary>
/// <see cref="IDatabaseTelemetryLogger"/> implementation that writes structured log entries
/// via <see cref="ILogger"/>.
/// Parameter values are never logged regardless of configuration.
/// SQL text is never included in log output.
/// </summary>
public sealed class DatabaseTelemetryLogger : IDatabaseTelemetryLogger
{
    private readonly ILogger<DatabaseTelemetryLogger> _logger;
    private readonly IOptionsMonitor<EfCoreObservabilityOptions> _options;

    // =========================================================================
    // High-performance log-definition delegates (LoggerMessage pattern).
    // =========================================================================

    private static readonly Action<ILogger, string, string, double, string, string?, Exception?> _slowCommand =
        LoggerMessage.Define<string, string, double, string, string?>(
            LogLevel.Warning,
            new EventId(1001, "SlowDatabaseCommand"),
            "Slow database command detected on {DbContext} [{CommandType}]: {ElapsedMs}ms [{Severity}] fingerprint={Fingerprint}");

    private static readonly Action<ILogger, string, string, double, string, string?, Exception?> _criticalCommand =
        LoggerMessage.Define<string, string, double, string, string?>(
            LogLevel.Critical,
            new EventId(1002, "CriticalDatabaseCommand"),
            "Critical database command on {DbContext} [{CommandType}]: {ElapsedMs}ms [{Severity}] fingerprint={Fingerprint}");

    private static readonly Action<ILogger, string, string, string, Exception?> _commandFailure =
        LoggerMessage.Define<string, string, string>(
            LogLevel.Error,
            new EventId(1003, "DatabaseCommandFailed"),
            "Database command failed on {DbContext} [{CommandType}] errorType={ErrorType}");

    private static readonly Action<ILogger, string, Exception?> _connectionFailure =
        LoggerMessage.Define<string>(
            LogLevel.Error,
            new EventId(1004, "DatabaseConnectionFailed"),
            "Database connection failed on {DbContext}");

    private static readonly Action<ILogger, string, string, Exception?> _transactionFailure =
        LoggerMessage.Define<string, string>(
            LogLevel.Error,
            new EventId(1005, "DatabaseTransactionFailed"),
            "Database transaction failed on {DbContext} during {Operation}");

    private static readonly Action<ILogger, string, string, Exception?> _saveChangesFailure =
        LoggerMessage.Define<string, string>(
            LogLevel.Error,
            new EventId(1006, "DatabaseSaveChangesFailed"),
            "SaveChanges failed on {DbContext} errorType={ErrorType}");

    public DatabaseTelemetryLogger(
        ILogger<DatabaseTelemetryLogger> logger,
        IOptionsMonitor<EfCoreObservabilityOptions> options)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(options);

        _logger = logger;
        _options = options;
    }

    // =========================================================================
    // IDatabaseTelemetryLogger
    // =========================================================================

    /// <inheritdoc/>
    public void LogSlowCommand(
        string dbContextName,
        string commandType,
        double elapsedMs,
        string severity,
        string? fingerprint = null)
    {
        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableStructuredLogging) return;

        if (severity == "Critical")
            _criticalCommand(_logger, dbContextName, commandType, elapsedMs, severity, fingerprint, null);
        else
            _slowCommand(_logger, dbContextName, commandType, elapsedMs, severity, fingerprint, null);
    }

    /// <inheritdoc/>
    public void LogCommandFailure(
        string dbContextName,
        string commandType,
        DatabaseErrorType errorType,
        Exception exception)
    {
        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableStructuredLogging) return;

        _commandFailure(_logger, dbContextName, commandType, errorType.ToString(), exception);
    }

    /// <inheritdoc/>
    public void LogConnectionFailure(string dbContextName, Exception exception)
    {
        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableStructuredLogging) return;

        _connectionFailure(_logger, dbContextName, exception);
    }

    /// <inheritdoc/>
    public void LogTransactionFailure(string dbContextName, string operation, Exception exception)
    {
        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableStructuredLogging) return;

        _transactionFailure(_logger, dbContextName, operation, exception);
    }

    /// <inheritdoc/>
    public void LogSaveChangesFailure(string dbContextName, DatabaseErrorType errorType, Exception exception)
    {
        var opts = _options.CurrentValue;
        if (!opts.Enabled || !opts.EnableStructuredLogging) return;

        _saveChangesFailure(_logger, dbContextName, errorType.ToString(), exception);
    }
}
