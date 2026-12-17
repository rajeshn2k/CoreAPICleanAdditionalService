namespace Core.Library.Clean.AdditionalService
{
    /// <summary>
    /// Message published when a person is updated
    /// </summary>
    public class PersonUpdatedMessage : IMessageBase
    {
        public string PersonId { get; set; }
        public PersonDTO PersonData { get; set; }
        public string MessageType => "PersonUpdated";
        public DateTime Timestamp { get; set; }
        public string CorrelationId { get; set; }
    }
}