namespace CyberPortal.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "CyberPortal.Api";
    public string Audience { get; set; } = "CyberPortal.Client";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public bool DemoOtpEnabled { get; set; } = true;
    public int OtpExpiryMinutes { get; set; } = 10;
    public int MaxOtpAttempts { get; set; } = 5;
    public int MaxFailedLogins { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
}
