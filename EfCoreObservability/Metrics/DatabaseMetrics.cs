using System.Diagnostics.Metrics;
using System.Diagnostics;
using EfCore.Observability.Abstractions;
using EfCore.Observability.Configuration;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.Metrics;

/// <summary>
/// Real <see cref="IDatabaseMetrics"/> implementation backed by
/// <see cref="System.Diagnostics.Metrics"/> instruments.
/// All instruments are created once at construction and reused for the lifetime
/// of the singleton. The <see cref="Meter"/> is disposed with this instance.
/// </summary>
public sealed class DatabaseMetrics : IDatabaseMetrics, IDisposable
{
    // -------------------------------------------------------------------------
    // Meter name — matches the ActivitySource name for consistent telemetry.
    // -------------------------------------------------------------------------
    public const string MeterName = "AdditionalService.EfCore.Observability";

    private readonly Meter _meter;

    // -------------------------------------------------------------------------
    // Command instruments
    // -------------------------------------------------------------------------
    private readonly Counter<long> _commandExecutedCounter;
    private readonly Counter<long> _commandFailedCounter;
    private readonly Counter<long> _commandCancelledCounter;
    private readonly Counter<long> _slowCommandCounter;
    private readonly Histogram<double> _commandDurationHistogram;

    // -------------------------------------------------------------------------
    // Connection instruments
    // -------------------------------------------------------------------------
    private readonly Counter<long> _connectionOpenedCounter;
    private readonly Counter<long> _connectionFailedCounter;
    private readonly Histogram<double> _connectionDurationHistogram;

    // -------------------------------------------------------------------------
    // Transaction instruments
    // -------------------------------------------------------------------------
    private readonly Counter<long> _transactionStartedCounter;
    private readonly Counter<long> _transactionCommittedCounter;
    private readonly Counter<long> _transactionRolledBackCounter;
    private readonly Histogram<double> _transactionDurationHistogram;

    // -------------------------------------------------------------------------
    // SaveChanges instruments
    // -------------------------------------------------------------------------
    private readonly Counter<long> _saveChangesCounter;
    private readonly Histogram<double> _saveChangesDurationHistogram;
    private readonly Counter<long> _concurrencyConflictCounter;

    // -------------------------------------------------------------------------
    // Materialization instruments
    // -------------------------------------------------------------------------
    private readonly Counter<long> _entityMaterializedCounter;
    private readonly Histogram<double> _materializationDurationHistogram;

    public DatabaseMetrics(IOptions<EfCoreObservabilityOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var boundaries = options.Value.HistogramBoundariesMs;

        _meter = new Meter(MeterName, "1.0.0");

        // Command
        _commandExecutedCounter = _meter.CreateCounter<long>(
            "db.client.commands.executed",
            unit: "{command}",
            description: "Number of database commands that completed successfully.");

        _commandFailedCounter = _meter.CreateCounter<long>(
            "db.client.commands.failed",
            unit: "{command}",
            description: "Number of database commands that failed with an exception.");

        _commandCancelledCounter = _meter.CreateCounter<long>(
            "db.client.commands.cancelled",
            unit: "{command}",
            description: "Number of database commands cancelled via CancellationToken.");

        _slowCommandCounter = _meter.CreateCounter<long>(
            "db.client.commands.slow",
            unit: "{command}",
            description: "Number of database commands that exceeded a configured slow-query threshold.");

        _commandDurationHistogram = _meter.CreateHistogram<double>(
            "db.client.commands.duration",
            unit: "ms",
            description: "Duration of database command execution in milliseconds.",
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = boundaries });

        // Connection
        _connectionOpenedCounter = _meter.CreateCounter<long>(
            "db.client.connections.opened",
            unit: "{connection}",
            description: "Number of EF-observed database connections successfully opened.");

        _connectionFailedCounter = _meter.CreateCounter<long>(
            "db.client.connections.failed",
            unit: "{connection}",
            description: "Number of EF-observed database connection open failures.");

        _connectionDurationHistogram = _meter.CreateHistogram<double>(
            "db.client.connections.open_duration",
            unit: "ms",
            description: "Duration of database connection open operations in milliseconds.",
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = boundaries });

        // Transaction
        _transactionStartedCounter = _meter.CreateCounter<long>(
            "db.client.transactions.started",
            unit: "{transaction}",
            description: "Number of database transactions started.");

        _transactionCommittedCounter = _meter.CreateCounter<long>(
            "db.client.transactions.committed",
            unit: "{transaction}",
            description: "Number of database transactions that committed successfully.");

        _transactionRolledBackCounter = _meter.CreateCounter<long>(
            "db.client.transactions.rolled_back",
            unit: "{transaction}",
            description: "Number of database transactions that were rolled back.");

        _transactionDurationHistogram = _meter.CreateHistogram<double>(
            "db.client.transactions.duration",
            unit: "ms",
            description: "Duration of database transactions from start to commit or rollback.",
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = boundaries });

        // SaveChanges
        _saveChangesCounter = _meter.CreateCounter<long>(
            "db.client.save_changes",
            unit: "{operation}",
            description: "Number of SaveChanges operations completed.");

        _saveChangesDurationHistogram = _meter.CreateHistogram<double>(
            "db.client.save_changes.duration",
            unit: "ms",
            description: "Duration of SaveChanges operations in milliseconds.",
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = boundaries });

        _concurrencyConflictCounter = _meter.CreateCounter<long>(
            "db.client.save_changes.concurrency_conflicts",
            unit: "{conflict}",
            description: "Number of optimistic concurrency conflicts detected during SaveChanges.");

        // Materialization
        _entityMaterializedCounter = _meter.CreateCounter<long>(
            "db.client.entities.materialized",
            unit: "{entity}",
            description: "Number of entities materialized from query results.");

        _materializationDurationHistogram = _meter.CreateHistogram<double>(
            "db.client.entities.materialization_duration",
            unit: "ms",
            description: "Per-instance entity materialization duration in milliseconds.",
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = boundaries });
    }

    // -------------------------------------------------------------------------
    // Command
    // -------------------------------------------------------------------------

    /// <inheritdoc/>
    public void RecordCommandExecuted(string dbContextName, string commandType, double elapsedMs)
    {
        var tags = BuildCommandTags(dbContextName, commandType);
        _commandExecutedCounter.Add(1, tags);
        _commandDurationHistogram.Record(elapsedMs, tags);
    }

    /// <inheritdoc/>
    public void RecordCommandFailed(string dbContextName, string commandType, DatabaseErrorType errorType)
    {
        var tags = new TagList
        {
            { "db.context", dbContextName },
            { "db.command_type", commandType },
            { "db.error_type", errorType.ToString().ToLowerInvariant() }
        };
        _commandFailedCounter.Add(1, tags);
    }

    /// <inheritdoc/>
    public void RecordCommandCancelled(string dbContextName, string commandType)
    {
        var tags = BuildCommandTags(dbContextName, commandType);
        _commandCancelledCounter.Add(1, tags);
    }

    /// <inheritdoc/>
    public void RecordSlowCommand(string dbContextName, string commandType, double elapsedMs, string severity)
    {
        var tags = new TagList
        {
            { "db.context", dbContextName },
            { "db.command_type", commandType },
            { "db.slow_severity", severity }
        };
        _slowCommandCounter.Add(1, tags);
    }

    // -------------------------------------------------------------------------
    // Connection
    // -------------------------------------------------------------------------

    /// <inheritdoc/>
    public void RecordConnectionOpened(string dbContextName, double elapsedMs)
    {
        var tags = BuildContextTag(dbContextName);
        _connectionOpenedCounter.Add(1, tags);
        _connectionDurationHistogram.Record(elapsedMs, tags);
    }

    /// <inheritdoc/>
    public void RecordConnectionFailed(string dbContextName)
    {
        var tags = BuildContextTag(dbContextName);
        _connectionFailedCounter.Add(1, tags);
    }

    // -------------------------------------------------------------------------
    // Transaction
    // -------------------------------------------------------------------------

    /// <inheritdoc/>
    public void RecordTransactionStarted(string dbContextName)
    {
        _transactionStartedCounter.Add(1, BuildContextTag(dbContextName));
    }

    /// <inheritdoc/>
    public void RecordTransactionCommitted(string dbContextName, double elapsedMs)
    {
        var tags = BuildContextTag(dbContextName);
        _transactionCommittedCounter.Add(1, tags);
        _transactionDurationHistogram.Record(elapsedMs, new TagList
        {
            { "db.context", dbContextName },
            { "db.transaction_outcome", "committed" }
        });
    }

    /// <inheritdoc/>
    public void RecordTransactionRolledBack(string dbContextName, double elapsedMs)
    {
        var tags = BuildContextTag(dbContextName);
        _transactionRolledBackCounter.Add(1, tags);
        _transactionDurationHistogram.Record(elapsedMs, new TagList
        {
            { "db.context", dbContextName },
            { "db.transaction_outcome", "rolled_back" }
        });
    }

    // -------------------------------------------------------------------------
    // SaveChanges
    // -------------------------------------------------------------------------

    /// <inheritdoc/>
    public void RecordSaveChanges(
        string dbContextName,
        double elapsedMs,
        string outcome,
        int addedCount,
        int modifiedCount,
        int deletedCount)
    {
        var tags = new TagList
        {
            { "db.context", dbContextName },
            { "db.outcome", outcome }
        };
        _saveChangesCounter.Add(1, tags);
        _saveChangesDurationHistogram.Record(elapsedMs, tags);
    }

    /// <inheritdoc/>
    public void RecordConcurrencyConflict(string dbContextName)
    {
        _concurrencyConflictCounter.Add(1, BuildContextTag(dbContextName));
    }

    // -------------------------------------------------------------------------
    // Materialization
    // -------------------------------------------------------------------------

    /// <inheritdoc/>
    public void RecordEntityMaterialized(string dbContextName, string entityTypeName, int count, double? elapsedMs)
    {
        var tags = new TagList
        {
            { "db.context", dbContextName },
            { "db.entity_type", entityTypeName }
        };
        _entityMaterializedCounter.Add(count, tags);

        if (elapsedMs.HasValue)
            _materializationDurationHistogram.Record(elapsedMs.Value, tags);
    }

    // -------------------------------------------------------------------------
    // Disposal
    // -------------------------------------------------------------------------

    public void Dispose() => _meter.Dispose();

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private static TagList BuildCommandTags(string dbContextName, string commandType) =>
        new()
        {
            { "db.context", dbContextName },
            { "db.command_type", commandType }
        };

    private static TagList BuildContextTag(string dbContextName) =>
        new() { { "db.context", dbContextName } };
}
