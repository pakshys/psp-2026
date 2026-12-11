namespace AuctionHub.Api;

public record UpdateAuctionRequest
{
    private readonly HashSet<string> _sent = [];

    public bool Sent(string propertyName) => _sent.Contains(propertyName);

    public string? Title
    {
        get;
        init { field = value; _sent.Add(nameof(Title)); }
    }

    public string? Description
    {
        get;
        init { field = value; _sent.Add(nameof(Description)); }
    }

    public string? Category
    {
        get;
        init { field = value; _sent.Add(nameof(Category)); }
    }

    public DateTimeOffset? StartAt
    {
        get;
        init { field = value; _sent.Add(nameof(StartAt)); }
    }

    public DateTimeOffset? EndAt
    {
        get;
        init { field = value; _sent.Add(nameof(EndAt)); }
    }

    public AuctionPricing? Pricing
    {
        get;
        init { field = value; _sent.Add(nameof(Pricing)); }
    }
}
