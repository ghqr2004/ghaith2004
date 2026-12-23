namespace CyberPortal.Application.Auth;

public sealed record RegisterRequest(
    string FullName,
    string Username,
    string Email,
    string Password,
    string? Major = null,
    string PreferredLang = "en");

public sealed record RegisterResponse(
    Guid? UserId,
    string Username,
    string Email,
    bool RequiresEmailVerification,
    string? DemoOtpCode = null,
    bool EmailSent = false,
    string? RegistrationToken = null,
    DateTimeOffset? ExpiresAt = null);

public sealed record ResendOtpResult(
    string? DemoOtpCode = null,
    bool EmailSent = false,
    string? RegistrationToken = null,
    DateTimeOffset? ExpiresAt = null);

public sealed record VerifyOtpRequest(
    string Identifier, // Email or @username
    string OtpCode,
    string? RegistrationToken = null);

public sealed record ResendOtpRequest(
    string Identifier,
    string? RegistrationToken = null);

public sealed record LoginRequest(
    string Identifier, // Email or @username
    string Password);

public sealed record VerifyLogin2FaRequest(
    string ChallengeToken,
    string OtpCode);

public sealed record ResendLogin2FaRequest(
    string ChallengeToken);

public sealed record LoginChallengeResponse(
    bool RequiresTwoFactor,
    bool TwoFactorSentViaEmail,
    string MaskedEmail,
    string? ChallengeToken = null,
    DateTimeOffset? ExpiresAt = null,
    string? DemoOtpCode = null,
    AuthResponse? Auth = null);

public sealed record RefreshTokenRequest(
    string RefreshToken);

public sealed record LogoutRequest(
    string? RefreshToken = null);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);

public sealed record CurrentUserDto(
    Guid Id,
    string FullName,
    string Username,
    string Email,
    string? Major,
    string PreferredLang,
    bool IsEmailVerified,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions,
    DateTimeOffset? LastLoginAt);

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    CurrentUserDto User);

public sealed record ActiveSessionDto(
    Guid Id,
    string DeviceSummary,
    string? MaskedIp,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt);
