using System.Buffers.Text;
using System.Text;
using AuctionHub.Application.Errors;

namespace AuctionHub.Application.Common;

public static class Cursor
{
    public static string Encode(DateTimeOffset createdAt, Guid id, string filters) =>
        Base64Url.EncodeToString(Encoding.UTF8.GetBytes($"{createdAt.UtcTicks}|{id}|{filters}"));

    public static (DateTimeOffset CreatedAt, Guid Id) Decode(string cursor, string filters)
    {
        try
        {
            var text = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(cursor));
            var parts = text.Split('|', 3);
            if (parts.Length != 3 || parts[2] != filters)
                throw new InvalidCursorException();

            return (new DateTimeOffset(long.Parse(parts[0]), TimeSpan.Zero), Guid.Parse(parts[1]));   
        }
        catch
        {
            throw new InvalidCursorException();
        }
    }
}