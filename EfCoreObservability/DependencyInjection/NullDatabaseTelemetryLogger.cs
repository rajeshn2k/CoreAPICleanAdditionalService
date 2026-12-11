using EfCore.Observability.Abstractions;

namespace EfCore.Observability.DependencyInjection;

/// <summary>
/// No-op implementation of <see cref="IDatabaseTelemetryLogger"/> used as a safe default
/// until the real logging implementation is registered in Phase 9.
/// </summary>
internal sealed class NullDatabaseTelemetryLogger : IDatabaseTelemetryLogger
{
    public void LogSlowCommand(string dbContextName, string commandType, double elapsedMs, string severity, string? fingerprint = null) { }
    public void LogCommandFailure(string dbContextName, string commandType, DatabaseErrorType errorType, Exception exception) { }
    public void LogConnectionFailure(string dbContextName, Exception exception) { }
    public void LogTransactionFailure(string dbContextName, string operation, Exception exception) { }
    public void LogSaveChangesFailure(string dbContextName, DatabaseErrorType errorType, Exception exception) { }
}
