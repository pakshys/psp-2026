using System.Text.Json.Serialization;

namespace AuctionHub.Api.Contracts.Common;

public record ErrorInfo(
    string Code,
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] object? Details,
    string RequestId);

public record ErrorResponse(ErrorInfo Error, DateTimeOffset ServerTime);
