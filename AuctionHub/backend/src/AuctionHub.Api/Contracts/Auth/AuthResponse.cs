using System.ComponentModel.DataAnnotations;

namespace AuctionHub.Api;

/// Authentication success response contains user (id, email, displayName, role), csrfToken, serverTime.
public record AuthResponse;