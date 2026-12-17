namespace Core.Library.Clean.AdditionalService
{
    /// <summary>
    /// Message published when a book is deleted
    /// </summary>
    public class BookDeletedMessage : IMessageBase
    {
        public string BookId { get; set; }
        public string MessageType => "BookDeleted";
        public DateTime Timestamp { get; set; }
        public string CorrelationId { get; set; }
    }
}