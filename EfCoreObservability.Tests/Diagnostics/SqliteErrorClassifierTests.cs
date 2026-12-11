using EfCore.Observability.Abstractions;
using EfCore.Observability.Diagnostics;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EfCore.Observability.Tests.Diagnostics;

public sealed class SqliteErrorClassifierTests
{
    private readonly SqliteErrorClassifier _classifier = new();

    // -------------------------------------------------------------------------
    // OperationCanceledException
    // -------------------------------------------------------------------------

    [Fact]
    public void Classify_OperationCanceledException_ReturnsCancellation()
    {
        var ex = new OperationCanceledException();
        Assert.Equal(DatabaseErrorType.Cancellation, _classifier.Classify(ex));
    }

    [Fact]
    public void Classify_TaskCanceledException_ReturnsCancellation()
    {
        // TaskCanceledException inherits OperationCanceledException
        var ex = new TaskCanceledException();
        Assert.Equal(DatabaseErrorType.Cancellation, _classifier.Classify(ex));
    }

    // -------------------------------------------------------------------------
    // SqliteException primary result codes
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData(19)]  // SQLITE_CONSTRAINT
    public void Classify_SqliteConstraintError_ReturnsConstraintViolation(int errorCode)
    {
        var ex = new SqliteException("constraint failed", errorCode);
        Assert.Equal(DatabaseErrorType.ConstraintViolation, _classifier.Classify(ex));
    }

    [Theory]
    [InlineData(5)]   // SQLITE_BUSY
    [InlineData(6)]   // SQLITE_LOCKED
    public void Classify_SqliteBusyOrLocked_ReturnsDeadlock(int errorCode)
    {
        var ex = new SqliteException("database is locked", errorCode);
        Assert.Equal(DatabaseErrorType.Deadlock, _classifier.Classify(ex));
    }

    [Theory]
    [InlineData(10)]  // SQLITE_IOERR
    [InlineData(14)]  // SQLITE_CANTOPEN
    [InlineData(26)]  // SQLITE_NOTADB
    public void Classify_SqliteConnectionErrors_ReturnsConnectionFailure(int errorCode)
    {
        var ex = new SqliteException("unable to open database", errorCode);
        Assert.Equal(DatabaseErrorType.ConnectionFailure, _classifier.Classify(ex));
    }

    [Fact]
    public void Classify_SqliteUnknownErrorCode_ReturnsOther()
    {
        var ex = new SqliteException("some unknown error", 999);
        Assert.Equal(DatabaseErrorType.Other, _classifier.Classify(ex));
    }

    // -------------------------------------------------------------------------
    // EF Core concurrency exception
    // -------------------------------------------------------------------------

    [Fact]
    public void Classify_DbUpdateConcurrencyException_ReturnsConcurrencyConflict()
    {
        var ex = new DbUpdateConcurrencyException("concurrency conflict");
        Assert.Equal(DatabaseErrorType.ConcurrencyConflict, _classifier.Classify(ex));
    }

    // -------------------------------------------------------------------------
    // Timeout
    // -------------------------------------------------------------------------

    [Fact]
    public void Classify_TimeoutException_ReturnsTimeout()
    {
        var ex = new TimeoutException();
        Assert.Equal(DatabaseErrorType.Timeout, _classifier.Classify(ex));
    }

    // -------------------------------------------------------------------------
    // Fallback
    // -------------------------------------------------------------------------

    [Fact]
    public void Classify_GenericException_ReturnsOther()
    {
        var ex = new InvalidOperationException("unexpected");
        Assert.Equal(DatabaseErrorType.Other, _classifier.Classify(ex));
    }

    [Fact]
    public void Classify_NullReferenceException_ReturnsOther()
    {
        var ex = new NullReferenceException();
        Assert.Equal(DatabaseErrorType.Other, _classifier.Classify(ex));
    }

    // -------------------------------------------------------------------------
    // Extended SQLite error codes (bit masking)
    // Extended codes have primary code in lower 8 bits, e.g. SQLITE_CONSTRAINT_UNIQUE = 2067 (19 | (1 << 8))
    // -------------------------------------------------------------------------

    [Fact]
    public void Classify_SqliteExtendedConstraintCode_ReturnsConstraintViolation()
    {
        // SQLITE_CONSTRAINT_UNIQUE = 2067 = 19 | (8 << 8)
        int extendedCode = 19 | (8 << 8);
        var ex = new SqliteException("UNIQUE constraint failed", extendedCode);
        Assert.Equal(DatabaseErrorType.ConstraintViolation, _classifier.Classify(ex));
    }
}
