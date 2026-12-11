namespace EfCore.Observability.Abstractions;

/// <summary>
/// Records database operation metrics.
/// Implementations must be thread-safe and singleton-lifetime compatible.
/// </summary>
public interface IDatabaseMetrics
{
    // -------------------------------------------------------------------------
    // Command metrics
    // -------------------------------------------------------------------------

    /// <summary>Records a successfully completed database command.</summary>
    /// <param name="dbContextName">Short name of the DbContext type (bounded cardinality).</param>
    /// <param name="commandType">Reader, NonQuery, or Scalar.</param>
    /// <param name="elapsedMs">Elapsed milliseconds from command start to completion.</param>
    void RecordCommandExecuted(string dbContextName, string commandType, double elapsedMs);

    /// <summary>Records a database command that failed with an exception.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="commandType">Reader, NonQuery, or Scalar.</param>
    /// <param name="errorType">Classified error category.</param>
    void RecordCommandFailed(string dbContextName, string commandType, DatabaseErrorType errorType);

    /// <summary>Records a database command that was cancelled by the caller.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="commandType">Reader, NonQuery, or Scalar.</param>
    void RecordCommandCancelled(string dbContextName, string commandType);

    /// <summary>Records a command whose duration exceeded a configured threshold.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="commandType">Reader, NonQuery, or Scalar.</param>
    /// <param name="elapsedMs">Elapsed milliseconds.</param>
    /// <param name="severity">Warning or Critical.</param>
    void RecordSlowCommand(string dbContextName, string commandType, double elapsedMs, string severity);

    // -------------------------------------------------------------------------
    // Connection metrics
    // -------------------------------------------------------------------------

    /// <summary>Records a successful EF-observed connection open and its duration.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="elapsedMs">Elapsed milliseconds for the connection open operation.</param>
    void RecordConnectionOpened(string dbContextName, double elapsedMs);

    /// <summary>Records a connection open failure.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    void RecordConnectionFailed(string dbContextName);

    // -------------------------------------------------------------------------
    // Transaction metrics
    // -------------------------------------------------------------------------

    /// <summary>Records the start of a database transaction.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    void RecordTransactionStarted(string dbContextName);

    /// <summary>Records a successful transaction commit and its duration.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="elapsedMs">Elapsed milliseconds from transaction start to commit.</param>
    void RecordTransactionCommitted(string dbContextName, double elapsedMs);

    /// <summary>Records a transaction rollback and its duration.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="elapsedMs">Elapsed milliseconds from transaction start to rollback.</param>
    void RecordTransactionRolledBack(string dbContextName, double elapsedMs);

    // -------------------------------------------------------------------------
    // SaveChanges metrics
    // -------------------------------------------------------------------------

    /// <summary>Records a completed SaveChanges operation.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="elapsedMs">Elapsed milliseconds for the SaveChanges operation.</param>
    /// <param name="outcome">Success, Failed, or Cancelled.</param>
    /// <param name="addedCount">Number of entities in Added state.</param>
    /// <param name="modifiedCount">Number of entities in Modified state.</param>
    /// <param name="deletedCount">Number of entities in Deleted state.</param>
    void RecordSaveChanges(
        string dbContextName,
        double elapsedMs,
        string outcome,
        int addedCount,
        int modifiedCount,
        int deletedCount);

    /// <summary>Records an optimistic concurrency conflict detected during SaveChanges.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    void RecordConcurrencyConflict(string dbContextName);

    // -------------------------------------------------------------------------
    // Materialization metrics
    // -------------------------------------------------------------------------

    /// <summary>Records one or more materialized entity instances.</summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="entityTypeName">Short CLR name of the entity type (bounded cardinality).</param>
    /// <param name="count">Number of instances materialized in this batch.</param>
    /// <param name="elapsedMs">
    /// Per-instance materialization duration in milliseconds, or null when detailed
    /// timing is disabled.
    /// </param>
    void RecordEntityMaterialized(string dbContextName, string entityTypeName, int count, double? elapsedMs);
}
