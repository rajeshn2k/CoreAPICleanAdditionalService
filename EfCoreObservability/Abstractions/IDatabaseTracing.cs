using System.Diagnostics;

namespace EfCore.Observability.Abstractions;

/// <summary>
/// Creates and manages <see cref="Activity"/> spans for database operations.
/// Implementations must be thread-safe and singleton-lifetime compatible.
/// </summary>
public interface IDatabaseTracing
{
    /// <summary>
    /// Starts an <see cref="Activity"/> span for a database command.
    /// Returns null when no listener is attached (zero-overhead when tracing is inactive).
    /// </summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <param name="commandType">Reader, NonQuery, or Scalar.</param>
    /// <param name="operationName">Logical operation label (e.g. "db.query").</param>
    /// <returns>The started <see cref="Activity"/>, or null if sampling rejects it.</returns>
    Activity? StartCommandActivity(string dbContextName, string commandType, string operationName);

    /// <summary>
    /// Starts an <see cref="Activity"/> span for a database connection open operation.
    /// Returns null when no listener is attached.
    /// </summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <returns>The started <see cref="Activity"/>, or null.</returns>
    Activity? StartConnectionActivity(string dbContextName);

    /// <summary>
    /// Starts an <see cref="Activity"/> span for a database transaction.
    /// Returns null when no listener is attached.
    /// </summary>
    /// <param name="dbContextName">Short name of the DbContext type.</param>
    /// <returns>The started <see cref="Activity"/>, or null.</returns>
    Activity? StartTransactionActivity(string dbContextName);

    /// <summary>
    /// Marks the activity as complete with the given outcome and stops it.
    /// Safe to call with a null activity.
    /// </summary>
    /// <param name="activity">The activity to complete. No-op if null.</param>
    /// <param name="outcome">Bounded outcome label: success, error, or cancelled.</param>
    /// <param name="elapsedMs">Elapsed milliseconds, added as a tag when provided.</param>
    void CompleteActivity(Activity? activity, string outcome, double? elapsedMs = null);

    /// <summary>
    /// Records an exception on the activity without stopping it.
    /// Safe to call with a null activity.
    /// </summary>
    /// <param name="activity">The activity to annotate. No-op if null.</param>
    /// <param name="exception">The exception to record.</param>
    void RecordException(Activity? activity, Exception exception);
}
