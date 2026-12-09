// Shared helper for policies, Section 13: published auctions keep inapplicable price fields null.

public static class PriceConfigChecks
{
    public static void RejectIfSet(object? value, string name, AuctionType type, List<AuctionError> errors)
    {
        if (value is not null)
            errors.Add(AuctionError.Validation($"{name} is not used by {type} auctions"));
    }
}
