namespace AuctionHub.Application.Identity;

public record LoginInput(
    string Email,
    string Password,
    string DeviceLabel
);