namespace EfCore.Observability.Abstractions;

/// <summary>
/// Emits structured telemetry log entries for notable database events.
/// Implementations must be thread-safe and must not throw exceptions.
/// </summary>
public interface IDatabaseTelemetryLogger
{
    /// <summary>Logs a warning or critical slow-query event.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="commandType">Reader, NonQuery, or Scalar.</param>
    /// <param name="elapsedMs">Measured command duration in milliseconds.</param>
    /// <param name="severity">Warning or Critical.</param>
    /// <param name="fingerprint">Optional query fingerprint (never raw SQL with parameters).</param>
    void LogSlowCommand(
        string dbContextName,
        string commandType,
        double elapsedMs,
        string severity,
        string? fingerprint = null);

    /// <summary>Logs a database command failure.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="commandType">Reader, NonQuery, or Scalar.</param>
    /// <param name="errorType">Classified error category.</param>
    /// <param name="exception">The original exception (message only; parameters must not be logged).</param>
    void LogCommandFailure(
        string dbContextName,
        string commandType,
        DatabaseErrorType errorType,
        Exception exception);

    /// <summary>Logs a database connection failure.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="exception">The original exception.</param>
    void LogConnectionFailure(string dbContextName, Exception exception);

    /// <summary>Logs a database transaction failure.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="operation">Commit or Rollback.</param>
    /// <param name="exception">The original exception.</param>
    void LogTransactionFailure(string dbContextName, string operation, Exception exception);

    /// <summary>Logs a SaveChanges failure.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="errorType">Classified error category.</param>
    /// <param name="exception">The original exception.</param>
    void LogSaveChangesFailure(string dbContextName, DatabaseErrorType errorType, Exception exception);
}
