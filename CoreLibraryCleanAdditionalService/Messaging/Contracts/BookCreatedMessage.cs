namespace Core.Library.Clean.AdditionalService
{
    /// <summary>
    /// Message published when a book is created
    /// </summary>
    public class BookCreatedMessage : IMessageBase
    {
        public string BookId { get; set; }
        public BookDTO BookData { get; set; }
        public string MessageType => "BookCreated";
        public DateTime Timestamp { get; set; }
        public string CorrelationId { get; set; }
    }
}