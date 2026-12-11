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
    private const int DeviceLabelMaxLength = 100;
    private static TimeSpan SessionLifetime = TimeSpan.FromDays(7);
    private const string emailPattern = @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$";

    public async Task<AuthResult> RegisterAsync(RegisterInput input)
    {
        var email = NormalizeEmail(input.Email);
        var displayName = (input.DisplayName ?? "").Trim();
        var password = input.Password ?? "";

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
        var label = NormalizeDeviceLabel(deviceLabel);

        var newSession = new Session
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokenGenerator.Hash(token),
            CsrfTokenHash = tokenGenerator.Hash(csrfToken),
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.Add(SessionLifetime),
            RevokedAt = null,
            DeviceLabel = label
        };

        await sessions.InsertAsync(newSession);

        return new AuthResult
        (
            User: user,
            SessionToken: token,
            CsrfToken: csrfToken
        );
    }

    private static string NormalizeDeviceLabel(string? label)
    {
        var trimmed = (label ?? "").Trim();
        if (trimmed.Length == 0)
            return "Unknown device";
        if (trimmed.Length > DeviceLabelMaxLength)
            return trimmed[..DeviceLabelMaxLength];
        else
            return trimmed;
    }

    public async Task<AuthResult> LoginAsync(LoginInput input)
    {
        var email = NormalizeEmail(input.Email);

        var existingUser = await users.GetByEmailAsync(email);
        if (existingUser == null)
            throw new InvalidCredentialsException();

        if (!passwordHasher.Verify(input.Password, existingUser.PasswordHash))
            throw new InvalidCredentialsException();

        if (existingUser.BlockedAt != null)
            throw new AccountBlockedException();

        return await CreateSessionAsync(existingUser, input.DeviceLabel);
    }

    public async Task<UserSession> AuthenticateAsync(string rawToken)
    {
        if (string.IsNullOrEmpty(rawToken))
            throw new UnauthenticatedException();

        var tokenHash = tokenGenerator.Hash(rawToken);

        var existingSession = await sessions.GetByTokenHashAsync(tokenHash);
        if (existingSession == null)
            throw new UnauthenticatedException();

        if (existingSession.RevokedAt != null || existingSession.ExpiresAt <= DateTimeOffset.UtcNow)
            throw new UnauthenticatedException();

        var user = await users.GetByIdAsync(existingSession.UserId);
        if (user == null)
            throw new UnauthenticatedException();
        
        if (user.BlockedAt != null)
            throw new AccountBlockedException();

        return new UserSession(User: user, Session: existingSession);
    }

    public async Task<string> RefreshCsrfTokenAsync(Guid sessionId)
    {
        var csrfToken = tokenGenerator.Generate();
        var csrfTokenHash = tokenGenerator.Hash(csrfToken);

        bool success = await sessions.UpdateCsrfTokenHashAsync(sessionId, csrfTokenHash);
        if (!success)
            throw new UnauthenticatedException();

        return csrfToken;
    }

    public async Task LogoutAsync(Guid sessionId, Guid userId) =>
        await sessions.RevokeAsync(sessionId, userId, DateTimeOffset.UtcNow);

    public async Task<List<Session>> ListActiveSessionsAsync(Guid userId) =>
        await sessions.GetAllActiveByUserIdAsync(userId, DateTimeOffset.UtcNow);

    public async Task RevokeSessionAsync(Guid userId, Guid sessionId)
    {
        var session = await sessions.GetByIdAsync(sessionId);

        if (session == null || session.UserId != userId)
            throw new NotFoundException();

        await sessions.RevokeAsync(sessionId, userId, DateTimeOffset.UtcNow);
    }
}