using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using AuctionHub.Application.Interfaces;

namespace AuctionHub.Infrastructure.Utilities;

public class TokenGenerator : ITokenGenerator
{
    private const int TokenSize = 32;

    public string Generate()
    {
        var token = RandomNumberGenerator.GetBytes(TokenSize);

        return Base64Url.EncodeToString(token);
    }

    public string Hash(string raw)
    {
        var bytes = Encoding.UTF8.GetBytes(raw);
        var hash = SHA256.HashData(bytes);

        return Convert.ToBase64String(hash);
    }
}