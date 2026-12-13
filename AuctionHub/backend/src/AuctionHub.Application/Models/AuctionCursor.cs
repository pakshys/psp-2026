using System.Buffers.Text;
using System.Text.Json;

namespace AuctionHub.Application.Models;

public sealed record AuctionCursor(DateTimeOffset CreatedAt, Guid Id, string Filters)
{
    public string Encode() => Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(this));

    public static AuctionCursor? TryDecode(string value)
    {
        try
        {
            return JsonSerializer.Deserialize<AuctionCursor>(Base64Url.DecodeFromChars(value));
        }
        catch (Exception e) when (e is FormatException or JsonException)
        {
            return null;
        }
    }
}