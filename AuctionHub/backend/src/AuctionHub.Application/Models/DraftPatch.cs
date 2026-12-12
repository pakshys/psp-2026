namespace AuctionHub.Application.Models;

// A value that may or may not have been supplied. default(Optional<T>) means "not supplied",
// so a supplied null (clear the field) is distinguishable from an omitted field (keep it).
public readonly record struct Optional<T>(bool IsSet, T Value)
{
    public static Optional<T> Of(T value) => new(true, value);

    // Returns the supplied value, or the current one when nothing was supplied.
    public T Or(T current) => IsSet ? Value : current;
}

public sealed record DraftPatch(
    Optional<string?> Title,
    Optional<string?> Description,
    Optional<AuctionCategory?> Category,
    Optional<DateTimeOffset?> StartAt,
    Optional<DateTimeOffset?> EndAt,
    Optional<AuctionPriceConfig?> Pricing);
