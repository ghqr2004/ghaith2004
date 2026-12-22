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

public interface ITokenService
{
    GeneratedAccessToken GenerateAccessToken(
        Guid userId,
        string username,
        string email,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> permissions);

    GeneratedRefreshToken GenerateRefreshToken();
    string HashSecret(string rawValue);
    bool FixedTimeEquals(string a, string b);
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
