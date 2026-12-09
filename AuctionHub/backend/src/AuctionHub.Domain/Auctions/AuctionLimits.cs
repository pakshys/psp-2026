public static class AuctionLimits
{
    public const long MaxPriceCents = 100_000_000;
    public const int MinStepSeconds = 10;
    public const int MaxStepSeconds = 24 * 60 * 60;

    public const int MinTitleLength = 5, MaxTitleLength = 120;
    public const int MinDescriptionLength = 20, MaxDescriptionLength = 5000;
    public static readonly TimeSpan MinStartDelay = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan MaxStartDelay = TimeSpan.FromDays(90);
    public static readonly TimeSpan MinDuration = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromDays(30);

    public const int MinCancelReasonLength = 10, MaxCancelReasonLength = 500;
}