using System.Diagnostics;
using EfCore.Observability.Abstractions;

namespace EfCore.Observability.Tracing;

/// <summary>
/// <see cref="IDatabaseTracing"/> implementation backed by an <see cref="ActivitySource"/>.
/// The source name matches the meter name so all telemetry originates from one logical component.
///
/// IMPORTANT: The host must NOT also register
/// <c>AddEntityFrameworkCoreInstrumentation()</c> alongside this framework,
/// as that would produce duplicate database spans.
/// </summary>
public sealed class DatabaseTracing : IDatabaseTracing, IDisposable
{
    // Activity source name — matches MeterName for consistent telemetry.
    public const string ActivitySourceName = "AdditionalService.EfCore.Observability";

    private readonly ActivitySource _source;

    public DatabaseTracing()
    {
        _source = new ActivitySource(ActivitySourceName, "1.0.0");
    }

    // =========================================================================
    // IDatabaseTracing
    // =========================================================================

    /// <inheritdoc/>
    public Activity? StartCommandActivity(string dbContextName, string commandType, string operationName)
    {
        var activity = _source.StartActivity(operationName, ActivityKind.Client);
        if (activity is null) return null;

        activity.SetTag("db.system", "sqlite");
        activity.SetTag("db.context", dbContextName);
        activity.SetTag("db.command_type", commandType);

        return activity;
    }

    /// <inheritdoc/>
    public Activity? StartConnectionActivity(string dbContextName)
    {
        var activity = _source.StartActivity("db.connection", ActivityKind.Client);
        if (activity is null) return null;

        activity.SetTag("db.system", "sqlite");
        activity.SetTag("db.context", dbContextName);

        return activity;
    }

    /// <inheritdoc/>
    public Activity? StartTransactionActivity(string dbContextName)
    {
        var activity = _source.StartActivity("db.transaction", ActivityKind.Client);
        if (activity is null) return null;

        activity.SetTag("db.system", "sqlite");
        activity.SetTag("db.context", dbContextName);

        return activity;
    }

    /// <inheritdoc/>
    public void CompleteActivity(Activity? activity, string outcome, double? elapsedMs = null)
    {
        if (activity is null) return;

        activity.SetTag("db.outcome", outcome);

        if (elapsedMs.HasValue)
            activity.SetTag("db.elapsed_ms", elapsedMs.Value);

        var status = outcome switch
        {
            "success" or "committed" or "rolled_back" => ActivityStatusCode.Ok,
            "error" => ActivityStatusCode.Error,
            _ => ActivityStatusCode.Unset
        };

        activity.SetStatus(status);
        activity.Stop();
    }

    /// <inheritdoc/>
    public void RecordException(Activity? activity, Exception exception)
    {
        if (activity is null) return;

        // Record exception using the OpenTelemetry semantic convention attributes.
        var tags = new ActivityTagsCollection
        {
            { "exception.type", exception.GetType().FullName },
            { "exception.message", exception.Message }
            // Stack trace intentionally omitted to avoid capturing parameter values
            // that may appear in inner exception messages.
        };

        activity.AddEvent(new ActivityEvent("exception", tags: tags));
        activity.SetStatus(ActivityStatusCode.Error, exception.Message);
    }

    // =========================================================================
    // IDisposable
    // =========================================================================

    public void Dispose() => _source.Dispose();
}
