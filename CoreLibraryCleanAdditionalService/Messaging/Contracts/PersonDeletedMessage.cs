namespace Core.Library.Clean.AdditionalService
{
    /// <summary>
    /// Message published when a person is deleted
    /// </summary>
    public class PersonDeletedMessage : IMessageBase
    {
        public string PersonId { get; set; }
        public string MessageType => "PersonDeleted";
        public DateTime Timestamp { get; set; }
        public string CorrelationId { get; set; }
    }
}