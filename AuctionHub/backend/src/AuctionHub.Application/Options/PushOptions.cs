namespace AuctionHub.Application.Options;

public class PushOptions
{
    public string VapidPublicKey { get; init; } = "";
    public string VapidPrivateKey { get; init; } = "";
    public string VapidSubject { get; init; } = "";
    public string[] AllowedHosts { get; init; } = [];
}