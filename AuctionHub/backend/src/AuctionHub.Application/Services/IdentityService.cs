using System.Text.RegularExpressions;
using AuctionHub.Application.Interfaces;
using AuctionHub.Application.Errors;
using AuctionHub.Application.Identity;
using AuctionHub.Domain.Accounts;

// Section 3.1, 13, 7.3

namespace AuctionHub.Application.Services;

public class IdentityService(
    IUserRepository users,
    ISessionRepository sessions,
    IPasswordHasher passwordHasher,
    ITokenGenerator tokenGenerator
    )
{
    private const int EmailMaxLength = 254;
    private const int DisplayNameMinLength = 2;
    private const int DisplayNameMaxLength = 50;
    private const int PasswordMinLength = 12;
    private const int PasswordMaxLength = 128;
    private static TimeSpan SessionLifetime = TimeSpan.FromDays(7);
    private const string emailPattern = @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$";

    public async Task<AuthResult> RegisterAsync(RegisterInput input)
    {
        var email = NormalizeEmail(input.Email);
        var displayName = (input.Email ?? "").Trim();
        var password = (input.Password ?? "").Trim();

        var errors = ValidateRegistration(email, displayName, password);
        if (errors.Count > 0)
            throw new AppValidationException(errors);

        var existingUser = await users.GetByEmailAsync(email);
        if (existingUser != null)
            throw new EmailExistsException();

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = displayName,
            PasswordHash = passwordHasher.Hash(password),
            Role = Role.MEMBER,
            BlockedAt = null,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await users.InsertAsync(user);

        return await CreateSessionAsync(user, input.DeviceLabel);
    }

    private static string NormalizeEmail(string? email) => (email ?? "").Trim().ToLower();

    private static Dictionary<string, string> ValidateRegistration(string email, string displayName, string password)
    {
        var errors = new Dictionary<string, string>();

        if (email.Length == 0)
            errors["email"] = "Email is required";
        else if (email.Length > EmailMaxLength)
            errors["email"] = $"Email must not be longer than {EmailMaxLength} characters";
        else if (!Regex.IsMatch(email, emailPattern))
            errors["email"] = "Invalid email format";

        if (displayName.Length < DisplayNameMinLength || displayName.Length > DisplayNameMaxLength)
            errors["displayName"] = $"Display name must be between {DisplayNameMinLength} and {DisplayNameMaxLength} characters long";

        if (password.Length < PasswordMinLength || password.Length > PasswordMaxLength)
            errors["password"] = $"Password must be between {PasswordMinLength} and {PasswordMaxLength} characters long";

        return errors;
    }

    private async Task<AuthResult> CreateSessionAsync(User user, string deviceLabel)
    {
        var token = tokenGenerator.Generate();
        var csrfToken = tokenGenerator.Generate();

        var newSession = new Session
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokenGenerator.Hash(token),
            CsrfTokenHash = tokenGenerator.Hash(csrfToken),
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.Add(SessionLifetime),
            RevokedAt = null,
            DeviceLabel = deviceLabel
        };

        await sessions.InsertAsync(newSession);

        return new AuthResult
        (
            User: user,
            SessionToken: token,
            CsrfToken: csrfToken
        );
    }
}

// Registration, password verification, sessions, CSRF, blocked-account guards.
// Trim email and lowercase before uniqueness checks
// Display names 2-50 chars long, not unique.
// Passwords 12-128 chars long.