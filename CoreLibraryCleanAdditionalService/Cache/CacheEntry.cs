namespace Core.Library.Clean.AdditionalService
{
    internal class CacheEntry
    {
        public object Value { get; set; }
        public DateTime Expiration { get; set; }
    }
}
