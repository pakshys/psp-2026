public static class PriceConfigChecks
{
    public static void RejectIfSet(object? value, string name, string field, AuctionType type, List<AuctionError> errors)
    {
        if (value is not null)
            errors.Add(AuctionError.Validation($"{name} is not used by {type} auctions", field));
    }
}
