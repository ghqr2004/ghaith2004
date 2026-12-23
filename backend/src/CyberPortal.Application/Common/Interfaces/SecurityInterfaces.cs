namespace CyberPortal.Application.Common.Interfaces;

public interface IPasswordHasher
{
    string Hash(string plainText);
    bool Verify(string plainText, string hash);
}

public sealed record GeneratedAccessToken(
    string Token,
    DateTimeOffset ExpiresAt,
    string Jti);

public sealed record GeneratedRefreshToken(
    string RawToken,
    string TokenHash,
    DateTimeOffset ExpiresAt);

public sealed record GeneratedTwoFactorChallenge(
    string Token,
    DateTimeOffset ExpiresAt);

public sealed record TwoFactorChallengeClaims(
    Guid UserId,
    Guid OtpId);

public sealed record PendingRegistrationData(
    string FullName,
    string Username,
    string Email,
    string PasswordHash,
    string? Major,
    string PreferredLang,
    string OtpHash);

public sealed record GeneratedPendingRegistrationToken(
    string Token,
    DateTimeOffset ExpiresAt);

public interface ITokenService
{
    GeneratedAccessToken GenerateAccessToken(
        Guid userId,
        string username,
        string email,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> permissions);

    GeneratedRefreshToken GenerateRefreshToken();
    GeneratedTwoFactorChallenge GenerateTwoFactorChallengeToken(Guid userId, Guid otpId, int expiresMinutes);
    TwoFactorChallengeClaims? ValidateTwoFactorChallengeToken(string token);
    GeneratedPendingRegistrationToken GeneratePendingRegistrationToken(PendingRegistrationData data, int expiresMinutes);
    PendingRegistrationData? ValidatePendingRegistrationToken(string token);
    string HashSecret(string rawValue);
    bool FixedTimeEquals(string a, string b);
}

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task<bool> SendOtpEmailAsync(
        string toEmail,
        string recipientName,
        string otpCode,
        string purpose,
        string preferredLang,
        CancellationToken cancellationToken = default);
}

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Username { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
    IReadOnlyCollection<string> Roles { get; }
    IReadOnlyCollection<string> Permissions { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
    bool HasPermission(string permissionCode);
}

public interface IAuditLogger
{
    Task LogAsync(
        string action,
        string entityType,
        string? entityId = null,
        Guid? actorUserId = null,
        object? metadata = null,
        CancellationToken cancellationToken = default);
}
