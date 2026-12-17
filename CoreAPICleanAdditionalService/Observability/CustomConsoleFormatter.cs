namespace Core.API.Clean.AdditionalService
{
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;
    using Microsoft.Extensions.Logging.Console;

    /*
     * 
     * Why REMOVE THIS FILE?

Because you explicitly requested that the default Microsoft Console and Debug providers be removed.

Your custom formatter was designed to format Console output. Without the Console provider, it will never be invoked.

OpenTelemetry will instead export structured log records containing your metadata.

You also don't need to manually retrieve MachineName and ProcessId in your logging middleware anymore because we registered them as OpenTelemetry resource attributes.

One other detail: I would not preserve ThreadId as a resource attribute. An asynchronous HTTP request can execute on different thread-pool threads as it progresses, so a thread ID captured at request entry would not reliably identify the thread producing each log.

If you absolutely require a thread ID for each individual log event, that requires a separate per-log enrichment implementation.

    */
    public sealed class CustomConsoleFormatter : ConsoleFormatter
    {
        public CustomConsoleFormatter()
            : base("custom")
        {
        }

        public override void Write<TState>(
            in LogEntry<TState> logEntry,
            IExternalScopeProvider? scopeProvider,
            TextWriter textWriter)
        {
            var scopes = new Dictionary<string, object?>();

            scopeProvider?.ForEachScope(
                (scope, state) =>
                {
                    if (scope is IEnumerable<KeyValuePair<string, object?>> properties)
                    {
                        foreach (var property in properties)
                        {
                            state[property.Key] = property.Value;
                        }
                    }
                },
                scopes);

            var timestamp = DateTimeOffset.Now;

            var level = GetLevel(logEntry.LogLevel);

            var application =
                GetValue(scopes, "Application");

            var environment =
                GetValue(scopes, "EnvironmentName");

            var correlationId =
                GetValue(scopes, "CorrelationId");

            var userId =
                GetValue(scopes, "UserId");

            var machineName = Environment.MachineName;

            var processId = Environment.ProcessId;

            var threadId = Environment.CurrentManagedThreadId;

            var message =
                logEntry.Formatter?.Invoke(
                    logEntry.State,
                    logEntry.Exception) ?? string.Empty;

            textWriter.Write(
                $"[{timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {level}] " +
                $"[{application}] " +
                $"[{environment}] " +
                $"[Machine: {machineName}] " +
                $"[Process: {processId}] " +
                $"[Thread: {threadId}] " +
                $"[CorrelationId: {correlationId}] " +
                $"[UserId: {userId}] " +
                $"{message}");

            if (logEntry.Exception is not null)
            {
                textWriter.WriteLine();
                textWriter.Write(logEntry.Exception);
            }

            textWriter.WriteLine();
        }

        private static string GetLevel(LogLevel level)
        {
            return level switch
            {
                LogLevel.Trace => "TRC",
                LogLevel.Debug => "DBG",
                LogLevel.Information => "INF",
                LogLevel.Warning => "WRN",
                LogLevel.Error => "ERR",
                LogLevel.Critical => "CRT",
                _ => "NON"
            };
        }

        private static string GetValue(
            Dictionary<string, object?> scopes,
            string key)
        {
            return scopes.TryGetValue(key, out var value)
                ? value?.ToString() ?? "-"
                : "-";
        }
    }

}
