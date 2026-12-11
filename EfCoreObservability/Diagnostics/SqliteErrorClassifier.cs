using EfCore.Observability.Abstractions;
using Microsoft.Data.Sqlite;

namespace EfCore.Observability.Diagnostics;

/// <summary>
/// Classifies <see cref="SqliteException"/> and standard .NET exceptions into
/// bounded <see cref="DatabaseErrorType"/> values for use as metric tags.
/// </summary>
/// <remarks>
/// SQLite error code reference:
/// https://www.sqlite.org/rescode.html
/// </remarks>
public sealed class SqliteErrorClassifier : IDbErrorClassifier
{
    // SQLite primary result codes (lower 8 bits of SqliteErrorCode)
    private const int SqliteConstraint = 19; // SQLITE_CONSTRAINT
    private const int SqliteBusy = 5;        // SQLITE_BUSY  (closest to deadlock)
    private const int SqliteLocked = 6;      // SQLITE_LOCKED
    private const int SqliteIoErr = 10;      // SQLITE_IOERR (connection / I/O level)
    private const int SqliteCantOpen = 14;   // SQLITE_CANTOPEN
    private const int SqliteNotADb = 26;     // SQLITE_NOTADB

    /// <inheritdoc/>
    public DatabaseErrorType Classify(Exception exception)
    {
        // Cancellation takes priority — check before provider-specific types
        if (exception is OperationCanceledException)
            return DatabaseErrorType.Cancellation;

        if (exception is SqliteException sqEx)
            return ClassifySqliteException(sqEx);

        // EF Core wraps some errors in DbUpdateConcurrencyException
        if (exception is Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
            return DatabaseErrorType.ConcurrencyConflict;

        // Timeout from task cancellation due to CommandTimeout
        if (exception is TimeoutException)
            return DatabaseErrorType.Timeout;

        return DatabaseErrorType.Other;
    }

    private static DatabaseErrorType ClassifySqliteException(SqliteException sqEx)
    {
        // Extract the primary result code (lower 8 bits strip extended codes)
        int primaryCode = sqEx.SqliteErrorCode & 0xFF;

        return primaryCode switch
        {
            SqliteConstraint => DatabaseErrorType.ConstraintViolation,
            SqliteBusy or SqliteLocked => DatabaseErrorType.Deadlock,
            SqliteIoErr or SqliteCantOpen or SqliteNotADb => DatabaseErrorType.ConnectionFailure,
            _ => DatabaseErrorType.Other
        };
    }
}
