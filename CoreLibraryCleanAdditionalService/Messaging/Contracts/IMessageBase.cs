namespace Core.Library.Clean.AdditionalService
{
    /// <summary>
    /// Base interface for all messages
    /// </summary>
    public interface IMessageBase
    {
        string MessageType { get; }
        DateTime Timestamp { get; }
        string CorrelationId { get; }
    }
}