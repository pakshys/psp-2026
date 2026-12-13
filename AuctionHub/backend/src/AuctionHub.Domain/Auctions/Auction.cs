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

    public AuctionError? UpdateDraft(
        string? title, string? description, AuctionCategory? category,
        DateTimeOffset? startAt, DateTimeOffset? endAt,
        AuctionPriceConfig pricing, DateTimeOffset now)
    {
        if (State != AuctionState.DRAFT)
            return AuctionError.InvalidState("only drafts can be edited");

        Title = title;
        Description = description;
        Category = category;
        StartAt = startAt;
        EndAt = endAt;
        pricing.AuctionId = Id;
        PriceConfig = pricing;
        Touch(now);
        return null;
    }

    // Returns an empty list on success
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
            errors.Add(AuctionError.Validation("title is required", "title"));
        else if (title.Length < AuctionLimits.MinTitleLength || title.Length > AuctionLimits.MaxTitleLength)
            errors.Add(AuctionError.Validation(
                $"title must be between {AuctionLimits.MinTitleLength} and {AuctionLimits.MaxTitleLength} characters", "title"));

        // Description
        string? description = Description?.Trim();
        if (string.IsNullOrEmpty(description))
            errors.Add(AuctionError.Validation("description is required", "description"));
        else if (description.Length < AuctionLimits.MinDescriptionLength || description.Length > AuctionLimits.MaxDescriptionLength)
            errors.Add(AuctionError.Validation(
                $"description must be between {AuctionLimits.MinDescriptionLength} and {AuctionLimits.MaxDescriptionLength} characters", "description"));

        // Category
        if (Category is null)
            errors.Add(AuctionError.Validation("category is required", "category"));

        // Schedule
        if (StartAt is null)
            errors.Add(AuctionError.Validation("start time is required", "startAt"));
        else
        {
            TimeSpan delay = StartAt.Value - now;
            if (delay < AuctionLimits.MinStartDelay || delay > AuctionLimits.MaxStartDelay)
                errors.Add(AuctionError.Validation(
                    $"start time must be between {AuctionLimits.MinStartDelay.TotalMinutes} minutes and {AuctionLimits.MaxStartDelay.TotalDays} days from now", "startAt"));
        }

        if (EndAt is null)
            errors.Add(AuctionError.Validation("end time is required", "endAt"));

        if (StartAt is not null && EndAt is not null)
        {
            TimeSpan duration = EndAt.Value - StartAt.Value;
            if (duration < AuctionLimits.MinDuration || duration > AuctionLimits.MaxDuration)
                errors.Add(AuctionError.Validation(
                    $"duration must be between {AuctionLimits.MinDuration.TotalMinutes} minutes and {AuctionLimits.MaxDuration.TotalDays} days", "endAt"));
        }

        // Pricing is always validated; date-dependent checks inside the policy are skipped when dates are missing
        errors.AddRange(policy.ValidateConfig(PriceConfig, StartAt, EndAt));

        if (errors.Count > 0)
            return errors;

        Title = title;
        Description = description;
        State = AuctionState.SCHEDULED;
        Touch(now);
        return errors;
    }

    public AuctionError? Start(DateTimeOffset now)
    {
        if (State != AuctionState.SCHEDULED)
            return AuctionError.InvalidState();
        if (now < StartAt)
            return AuctionError.InvalidState("auction has not reached its start time");
        State = AuctionState.ACTIVE;
        Touch(now);
        return null;
    }

    public AuctionError? End(DateTimeOffset now)
    {
        if (State != AuctionState.ACTIVE)
            return AuctionError.InvalidState();
        State = AuctionState.ENDED;
        EndedAt = now;
        Touch(now);
        return null;
    }

    public AuctionError? CancelBySeller(Guid personId, string? reason, DateTimeOffset now)
    {
        if (personId != SellerId)
            return AuctionError.Forbidden();
        if (State != AuctionState.SCHEDULED || now >= StartAt)
            return AuctionError.InvalidState("can only cancel before the auction starts");
        reason = reason?.Trim() ?? "";
        if (reason.Length < AuctionLimits.MinCancelReasonLength || reason.Length > AuctionLimits.MaxCancelReasonLength)
            return AuctionError.Validation($"reason must be between {AuctionLimits.MinCancelReasonLength} and {AuctionLimits.MaxCancelReasonLength} characters", "reason");
        State = AuctionState.CANCELLED;
        CancelledAt = now;
        CancelledBy = personId;
        CancellationReason = reason;
        Touch(now);
        return null;
    }

    public AuctionError? CancelByAdmin(Guid adminId, string? reason, DateTimeOffset now)
    {
        if (State != AuctionState.ACTIVE && State != AuctionState.SCHEDULED)
            return AuctionError.InvalidState();
       
        reason = reason?.Trim() ?? "";
        if (reason.Length < AuctionLimits.MinCancelReasonLength || reason.Length > AuctionLimits.MaxCancelReasonLength)
            return AuctionError.Validation($"reason must be between {AuctionLimits.MinCancelReasonLength} and {AuctionLimits.MaxCancelReasonLength} characters", "reason");

        State = AuctionState.CANCELLED;
        CancelledAt = now;
        CancelledBy = adminId;
        CancellationReason = reason;
        Touch(now);
        return null;
    }

    public bool IsFinal => 
        State == AuctionState.ENDED || State == AuctionState.CANCELLED;

    public bool IsParticipationOpen(DateTimeOffset now) => 
        State == AuctionState.ACTIVE && now < EndAt;

    public AuctionError? EnsureDeletable()
    {
        if (State != AuctionState.DRAFT)
            return AuctionError.InvalidState("only drafts can be deleted");
        return null;
    }

    public EffectiveAuctionState EffectiveState(DateTimeOffset now)
    {
        if ((State == AuctionState.SCHEDULED || State == AuctionState.ACTIVE) && now >= EndAt)
            return EffectiveAuctionState.FINALIZING;
        if (State == AuctionState.SCHEDULED && now >= StartAt)
            return EffectiveAuctionState.ACTIVE;
        return Enum.Parse<EffectiveAuctionState>(State.ToString());
    }

    // Returns true if the auction should be ended
    public bool ApplyDueTransitions(DateTimeOffset now)
    {
        if (State == AuctionState.SCHEDULED && now >= StartAt)
            Start(now);
        return State == AuctionState.ACTIVE && now >= EndAt;
    }

    public AuctionError? RecordOffer(Offer offer, DateTimeOffset now)
    {
        if (offer.BidderId == SellerId)
            return AuctionError.Forbidden("seller cannot participate in their own auction");
        if (!IsParticipationOpen(now))
            return AuctionError.NotActive();

        OfferSequence++;
        offer.Sequence = OfferSequence;
        if (Type == AuctionType.ASCENDING)
            HighestOfferId = offer.Id;
        Touch(now);
        return null;
    }
    private void Touch(DateTimeOffset now)
    {
        Revision++;
        UpdatedAt = now;
    }

}