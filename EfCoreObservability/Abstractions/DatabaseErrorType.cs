namespace EfCore.Observability.Abstractions;

/// <summary>
/// Classifies a database exception into a bounded set of error categories.
/// Used as a metric tag value to avoid high-cardinality error strings.
/// </summary>
public enum DatabaseErrorType
{
    /// <summary>Command or connection timed out.</summary>
    Timeout,

    /// <summary>The database connection could not be established or was lost.</summary>
    ConnectionFailure,

    /// <summary>A deadlock was detected by the database engine.</summary>
    Deadlock,

    /// <summary>A unique, foreign-key, check, or other constraint was violated.</summary>
    ConstraintViolation,

    /// <summary>An optimistic concurrency conflict occurred (row version mismatch).</summary>
    ConcurrencyConflict,

    /// <summary>The operation was cancelled by the caller via CancellationToken.</summary>
    Cancellation,

    /// <summary>Any database exception that does not fit a more specific category.</summary>
    Other
}
