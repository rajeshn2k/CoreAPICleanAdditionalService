namespace Core.Library.Clean.AdditionalService
{
    /// <summary>
    /// Represents a message stored in the in-memory message channel.
    /// </summary>
    public sealed class InMemoryMessage
    {
        /// <summary>
        /// Actual Message in OBJECT
        /// </summary>
        public required object Message { get; init; }

        public required string MessageType { get; init; }

        public required string RoutingKey { get; init; }

        public required string CorrelationId { get; init; }

        public DateTime Timestamp { get; init; }
    }
}
