// Model, Section 13

public class Auction
{
    public Guid Id { get; set; }
    public Guid SellerId { get; set; }
    public string? Title { get; set; }

    public string? Description { get; set; }
    public AuctionType Type { get; set; }
    public AuctionState State { get; set; }
    public DateTimeOffset? StartAt { get; set; }
    public DateTimeOffset? EndAt { get; set; }
    public long Revision { get; set; }
    public long OfferSequence { get; set; }
    public Guid? HighestOfferId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public Guid? CancelledBy { get; set; }
    public string? CancellationReason { get; set; }

    public AuctionPriceConfig PriceConfig { get; set; } = new();
    public AuctionCategory? Category { get; set; }


    public static Auction CreateDraft(Guid sellerId, AuctionType type, DateTimeOffset now)
    {
        Auction draft = new Auction()
        {
            Id =  Guid.NewGuid(),
            Type = type,
            SellerId = sellerId,
            State = AuctionState.DRAFT,
            Revision = 1,
            OfferSequence = 0,
            CreatedAt = now,
            UpdatedAt = now,
        };
        draft.PriceConfig.AuctionId = draft.Id;
        return draft;

    }

    // Section 4.2 and 6.1: full validation happens on publication. Returns an empty list on success.
    public List<AuctionError> Publish(DateTimeOffset now, IAuctionPolicy policy)
    {
        List<AuctionError> errors = new List<AuctionError>();

        // If state is not DRAFT there is no point to check anything else
        if (State != AuctionState.DRAFT)
        {
            errors.Add(AuctionError.InvalidState("only drafts can be published"));
            return errors;
        }

        // Title
        string? title = Title?.Trim();
        if (string.IsNullOrEmpty(title))
            errors.Add(AuctionError.Validation("title is required"));
        else if (title.Length < AuctionLimits.MinTitleLength || title.Length > AuctionLimits.MaxTitleLength)
            errors.Add(AuctionError.Validation(
                $"title must be between {AuctionLimits.MinTitleLength} and {AuctionLimits.MaxTitleLength} characters"));

        // Description
        string? description = Description?.Trim();
        if (string.IsNullOrEmpty(description))
            errors.Add(AuctionError.Validation("description is required"));
        else if (description.Length < AuctionLimits.MinDescriptionLength || description.Length > AuctionLimits.MaxDescriptionLength)
            errors.Add(AuctionError.Validation(
                $"description must be between {AuctionLimits.MinDescriptionLength} and {AuctionLimits.MaxDescriptionLength} characters"));

        // Category
        if (Category is null)
            errors.Add(AuctionError.Validation("category is required"));

        // Schedule
        if (StartAt is null)
            errors.Add(AuctionError.Validation("start time is required"));
        else
        {
            TimeSpan delay = StartAt.Value - now;
            if (delay < AuctionLimits.MinStartDelay || delay > AuctionLimits.MaxStartDelay)
                errors.Add(AuctionError.Validation(
                    $"start time must be between {AuctionLimits.MinStartDelay.TotalMinutes} minutes and {AuctionLimits.MaxStartDelay.TotalDays} days from now"));
        }

        if (EndAt is null)
            errors.Add(AuctionError.Validation("end time is required"));

        if (StartAt is not null && EndAt is not null)
        {
            TimeSpan duration = EndAt.Value - StartAt.Value;
            if (duration < AuctionLimits.MinDuration || duration > AuctionLimits.MaxDuration)
                errors.Add(AuctionError.Validation(
                    $"duration must be between {AuctionLimits.MinDuration.TotalMinutes} minutes and {AuctionLimits.MaxDuration.TotalDays} days"));

            errors.AddRange(policy.ValidateConfig(PriceConfig, StartAt.Value, EndAt.Value));
        }

        if (errors.Count > 0)
            return errors;

        Title = title;
        Description = description;
        State = AuctionState.SCHEDULED;
        Touch(now);
        return errors;
    }

    private void Touch(DateTimeOffset now)
    {
        Revision++;
        UpdatedAt = now;
    }

}