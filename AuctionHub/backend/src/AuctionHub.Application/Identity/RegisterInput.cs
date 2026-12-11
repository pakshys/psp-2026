namespace AuctionHub.Application.Identity;

public record RegisterInput(
    string Email,
    string DisplayName,
    string Password,
    string DeviceLabel
);