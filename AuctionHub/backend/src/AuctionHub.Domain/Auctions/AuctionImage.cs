// Model, Section 13
public class AuctionImage
{
    public Guid Id { get; set; }
    public Guid AuctionId { get; set; }
    public required string StorageKey { get; set; }
    public int Position { get; set; }
    public Media MediaType { get; set; }
    public int SizeBytes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
