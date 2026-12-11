using System.Diagnostics;
using EfCore.Observability.Abstractions;

namespace EfCore.Observability.DependencyInjection;

/// <summary>
/// No-op implementation of <see cref="IDatabaseTracing"/> used as a safe default
/// until the real tracing implementation is registered in Phase 8.
/// </summary>
internal sealed class NullDatabaseTracing : IDatabaseTracing
{
    public Activity? StartCommandActivity(string dbContextName, string commandType, string operationName) => null;
    public Activity? StartConnectionActivity(string dbContextName) => null;
    public Activity? StartTransactionActivity(string dbContextName) => null;
    public void CompleteActivity(Activity? activity, string outcome, double? elapsedMs = null) { }
    public void RecordException(Activity? activity, Exception exception) { }
}
