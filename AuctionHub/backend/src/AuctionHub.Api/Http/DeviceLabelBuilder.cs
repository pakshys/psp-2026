namespace AuctionHub.Api.Http;

public static class DeviceLabelBuilder
{
    public static string From (string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
            return "Unknown device";

        var browser = 
            userAgent.Contains("Edg") ? "Edge" :
            userAgent.Contains("Firefox") ? "Firefox" :
            userAgent.Contains("Chrome") ? "Chrome" :
            userAgent.Contains("Safari") ? "Safari" :
            null;

        var os =
            userAgent.Contains("Android") ? "Android" :
            userAgent.Contains("iPhone") || userAgent.Contains("iPad") ? "iOS" :
            userAgent.Contains("Windows") ? "Windows" :
            userAgent.Contains("Mac OS X") ? "macOS" :
            userAgent.Contains("Linux") ? "Linux" :
            null;

        if (browser is null && os is null) return "Unknown device";
        if (browser is null) return os!;
        if (os is null) return browser;
        return $"{browser} on {os}";
    }
}