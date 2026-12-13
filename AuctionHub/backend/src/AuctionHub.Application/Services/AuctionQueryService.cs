// Section 7.1, 8.2, 5.3, 18.2

using AuctionHub.Application.Errors;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Models;

namespace AuctionHub.Application.Services;

public sealed class AuctionQueryService(
    IUnitOfWork uow,
    IAuctionRepository auctions,
    IUserRepository users,
    IImageRepository images
)
{
    public async Task<AuctionView> GetDetailAsync(Guid auctionId, Guid? viewerId, CancellationToken ct = default)
    {
        await uow.BeginAsync(ct);
        var now = await uow.GetDbTimeAsync(ct);

        var auction = await auctions.GetAuctionAsync(auctionId, ct) ?? throw new NotFoundException();

        if (auction.State == AuctionState.DRAFT && auction.SellerId != viewerId)
            throw new NotFoundException();

        var seller = await users.GetByIdAsync(auction.SellerId) ?? throw new NotFoundException();

        var view = await BuildViewAsync(auction, seller.DisplayName, viewerId, now, ct);
        await uow.CommitAsync(ct);
        return view;
    }

    private static readonly string[] DefaultStates = ["SCHEDULED", "ACTIVE", "FINALIZING"];

    private static readonly string[] SellingDefaultStates = ["DRAFT", "SCHEDULED", "ACTIVE", "FINALIZING"];

    private static readonly string[] Scopes = ["selling", "participating", "watching"];

    public Task<AuctionPage> ListPublicAsync(
        string? q, string? category, string? type, string? state,
        int? limit, string? cursor, Guid? viewerId, CancellationToken ct = default) =>
        ListCoreAsync(null, null, q, category, type, state, limit, cursor, viewerId, ct);

    public Task<AuctionPage> ListPersonalAsync(
        Guid userId, string? scope, string? q, string? category, string? type, string? state,
        int? limit, string? cursor, CancellationToken ct = default)
    {
        if (scope is null || !Scopes.Contains(scope))
            throw new AppValidationException(new Dictionary<string, string>
            {
                ["scope"] = "Must be one of: selling, participating, watching."
            });

        return ListCoreAsync(scope, userId, q, category, type, state, limit, cursor, userId, ct);
    }

    private async Task<AuctionPage> ListCoreAsync(
        string? scope, Guid? userId,
        string? q, string? category, string? type, string? state,
        int? limit, string? cursor, Guid? viewerId, CancellationToken ct)
    {
        // 1. Validate input
        var errors = new Dictionary<string, string>();
        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        if (q is { Length: > 100 }) errors["q"] = "Search text must be at most 100 characters.";

        var categoryFilter = ParseEnum<AuctionCategory>(category, "category", errors);
        var typeFilter = ParseEnum<AuctionType>(type, "type", errors);
        var stateFilter = ParseEnum<EffectiveAuctionState>(state, "state", errors);
        if (stateFilter == EffectiveAuctionState.DRAFT && scope != "selling")
            errors["state"] = "Drafts are only listed with scope=selling.";

        int take = limit ?? 20;
        if (take is < 1 or > 100) errors["limit"] = "Limit must be between 1 and 100.";

        if (errors.Count > 0) throw new AppValidationException(errors);

        // 2. Decode the cursor; it must have been issued for the same filters
        var filterKey = $"{scope}|{q}|{category}|{type}|{state}";
        AuctionCursor? after = null;
        if (cursor is not null)
        {
            after = AuctionCursor.TryDecode(cursor);
            if (after is null || after.Filters != filterKey) throw new InvalidCursorException();
        }

        // 3. Query one extra row to know whether there is a next page
        await uow.BeginAsync(ct);
        var now = await uow.GetDbTimeAsync(ct);

        string[] states = stateFilter is { } s ? [s.ToString()]
            : scope == "selling" ? SellingDefaultStates
            : DefaultStates;

        var rows = await auctions.ListPublicAsync(new AuctionListQuery(
            EscapeLike(q), categoryFilter, typeFilter, states,
            after?.CreatedAt, after?.Id, take + 1,
            Scope: scope, UserId: userId), now, ct);

        bool hasMore = rows.Count > take;
        if (hasMore) rows.RemoveAt(rows.Count - 1);

        var items = new List<AuctionView>(rows.Count);
        foreach (var (auction, sellerName) in rows)
            items.Add(await BuildViewAsync(auction, sellerName, viewerId, now, ct));

        await uow.CommitAsync(ct);

        // 4. Next cursor = position of the last returned row
        string? nextCursor = hasMore
            ? new AuctionCursor(rows[rows.Count - 1].Auction.CreatedAt, rows[rows.Count - 1].Auction.Id, filterKey).Encode()
            : null;

        return new AuctionPage(items, nextCursor, now);
    }

    private async Task<AuctionView> BuildViewAsync(
        Auction auction, string sellerName, Guid? viewerId, DateTimeOffset now, CancellationToken ct)
    {
        var state = auction.EffectiveState(now);
        var (current, minimum, next) = await ComputePricesAsync(auction, state, now, ct);

        bool watching = viewerId is { } v && await auctions.IsWatchingAsync(v, auction.Id, ct);
        AuctionResult? result = auction.State == AuctionState.ENDED
            ? await auctions.GetResultAsync(auction.Id, ct)
            : null;

        var imgs = await images.ListAsync(auction.Id, ct);

        return new AuctionView(auction, sellerName, state, current, minimum, next, watching, result, imgs, now);
    }

    // Accepts only exact names ("ACTIVE"), not numbers ("1") or other casings.
    private static T? ParseEnum<T>(string? value, string field, Dictionary<string, string> errors)
        where T : struct, Enum
    {
        if (value is null) return null;
        if (Enum.GetNames<T>().Contains(value)) return Enum.Parse<T>(value);
        errors[field] = $"Must be one of: {string.Join(", ", Enum.GetNames<T>())}.";
        return null;
    }

    // Makes %, _ and \ in the search text literal for ILIKE.
    private static string? EscapeLike(string? q) =>
        q?.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");

    private async Task<(long? Current, long? Minimum, DateTimeOffset? Next)> ComputePricesAsync(
        Auction auction, EffectiveAuctionState state, DateTimeOffset now, CancellationToken ct)
    {
        var cfg = auction.PriceConfig;

        switch (auction.Type)
        {
            case AuctionType.ASCENDING:
            {
                if (cfg.StartingPriceCents is null) return (null, null, null);
                var highest = await auctions.GetHighestOfferAmountAsync(auction.Id, ct);
                return highest is null
                    ? (cfg.StartingPriceCents, cfg.StartingPriceCents, null)
                    : (highest, highest + cfg.IncrementCents, null);
            }

            case AuctionType.DESCENDING:
            {
                if (state != EffectiveAuctionState.ACTIVE) return (null, null, null);

                var startAt = auction.StartAt!.Value;
                var price = new DescendingPolicy().CurrentPriceCents(cfg, startAt, now);

                DateTimeOffset? nextChange = null;
                if (price > cfg.FloorPriceCents)
                {
                    long step = cfg.StepSeconds!.Value;
                    long elapsed = (long)(now - startAt).TotalSeconds;
                    nextChange = startAt.AddSeconds((elapsed / step + 1) * step);
                }
                return (price, null, nextChange);
            }

            default:
                return (null, null, null);
        }
    }
}
