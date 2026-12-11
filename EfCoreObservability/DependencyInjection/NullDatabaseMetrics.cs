using EfCore.Observability.Abstractions;

namespace EfCore.Observability.DependencyInjection;

/// <summary>
/// No-op implementation of <see cref="IDatabaseMetrics"/> used as a safe default
/// until the real metrics implementation is registered in Phase 2.
/// </summary>
internal sealed class NullDatabaseMetrics : IDatabaseMetrics
{
    public void RecordCommandExecuted(string dbContextName, string commandType, double elapsedMs) { }
    public void RecordCommandFailed(string dbContextName, string commandType, DatabaseErrorType errorType) { }
    public void RecordCommandCancelled(string dbContextName, string commandType) { }
    public void RecordSlowCommand(string dbContextName, string commandType, double elapsedMs, string severity) { }
    public void RecordConnectionOpened(string dbContextName, double elapsedMs) { }
    public void RecordConnectionFailed(string dbContextName) { }
    public void RecordTransactionStarted(string dbContextName) { }
    public void RecordTransactionCommitted(string dbContextName, double elapsedMs) { }
    public void RecordTransactionRolledBack(string dbContextName, double elapsedMs) { }
    public void RecordSaveChanges(string dbContextName, double elapsedMs, string outcome, int addedCount, int modifiedCount, int deletedCount) { }
    public void RecordConcurrencyConflict(string dbContextName) { }
    public void RecordEntityMaterialized(string dbContextName, string entityTypeName, int count, double? elapsedMs) { }
}
