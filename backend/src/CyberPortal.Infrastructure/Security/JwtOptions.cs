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

    public bool DemoOtpEnabled { get; set; } = false;
    public bool LoginTwoFactorEnabled { get; set; } = false;
    public int OtpExpiryMinutes { get; set; } = 10;
    public int MaxOtpAttempts { get; set; } = 5;
    public int MaxFailedLogins { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
}

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "University Cybersecurity Portal";
    public string BrevoApiKey { get; set; } = string.Empty;
    public string ResendApiKey { get; set; } = string.Empty;
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public bool SmtpEnableSsl { get; set; } = true;
    public string SmtpUser { get; set; } = string.Empty;
    public string SmtpPassword { get; set; } = string.Empty;
}
