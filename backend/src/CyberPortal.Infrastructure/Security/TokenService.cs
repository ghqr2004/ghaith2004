using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CyberPortal.Application.Common.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CyberPortal.Infrastructure.Security;

public sealed class TokenService(IOptions<JwtOptions> options) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    public GeneratedAccessToken GenerateAccessToken(
        Guid userId,
        string username,
        string email,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> permissions)
    {
        if (string.IsNullOrWhiteSpace(_options.SigningKey) || _options.SigningKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey must be configured with at least 32 characters (use dotnet user-secrets or environment variables).");
        }

        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(_options.AccessTokenMinutes);
        var jti = Guid.NewGuid().ToString("N");

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, username),
            new(ClaimTypes.Name, username),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, jti)
        };

        foreach (var role in roles.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        foreach (var permission in permissions.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            claims.Add(new Claim("permission", permission));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: creds);

        return new GeneratedAccessToken(
            Token: new JwtSecurityTokenHandler().WriteToken(jwt),
            ExpiresAt: expiresAt,
            Jti: jti);
    }

    public GeneratedRefreshToken GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        var raw = Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

        return new GeneratedRefreshToken(
            RawToken: raw,
            TokenHash: HashSecret(raw),
            ExpiresAt: DateTimeOffset.UtcNow.AddDays(_options.RefreshTokenDays));
    }

    public GeneratedTwoFactorChallenge GenerateTwoFactorChallengeToken(Guid userId, Guid otpId, int expiresMinutes)
    {
        if (string.IsNullOrWhiteSpace(_options.SigningKey) || _options.SigningKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey must be configured with at least 32 characters.");
        }

        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(Math.Max(1, expiresMinutes));
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, otpId.ToString()),
            new Claim("typ", "2fa_challenge")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Dedicated audience ensures a 2FA challenge token can never be accepted as a normal Bearer access token.
        var jwt = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: $"{_options.Audience}.2fa",
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: creds);

        return new GeneratedTwoFactorChallenge(
            Token: new JwtSecurityTokenHandler().WriteToken(jwt),
            ExpiresAt: expiresAt);
    }

    public TwoFactorChallengeClaims? ValidateTwoFactorChallengeToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token) ||
            string.IsNullOrWhiteSpace(_options.SigningKey) ||
            _options.SigningKey.Length < 32)
        {
            return null;
        }

        try
        {
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _options.Issuer,
                ValidateAudience = true,
                ValidAudience = $"{_options.Audience}.2fa",
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(15)
            };

            var principal = handler.ValidateToken(token, parameters, out var validatedToken);
            if (validatedToken is not JwtSecurityToken jwtToken ||
                !string.Equals(jwtToken.Header.Alg, SecurityAlgorithms.HmacSha256, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var typ = principal.FindFirst("typ")?.Value;
            if (!string.Equals(typ, "2fa_challenge", StringComparison.Ordinal))
            {
                return null;
            }

            var sub = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            var jti = principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
            if (!Guid.TryParse(sub, out var userId) || !Guid.TryParse(jti, out var otpId))
            {
                return null;
            }

            return new TwoFactorChallengeClaims(userId, otpId);
        }
        catch
        {
            return null;
        }
    }

    public GeneratedPendingRegistrationToken GeneratePendingRegistrationToken(PendingRegistrationData data, int expiresMinutes)
    {
        if (string.IsNullOrWhiteSpace(_options.SigningKey) || _options.SigningKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey must be configured with at least 32 characters.");
        }

        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(Math.Max(1, expiresMinutes));
        var claims = new List<Claim>
        {
            new("typ", "pending_reg"),
            new("fn", data.FullName),
            new("un", data.Username),
            new("em", data.Email),
            new("ph", data.PasswordHash),
            new("lg", data.PreferredLang == "ar" ? "ar" : "en"),
            new("oh", data.OtpHash),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        if (!string.IsNullOrWhiteSpace(data.Major))
        {
            claims.Add(new Claim("mj", data.Major));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Dedicated audience ensures a pending registration token can never be used as an access token or 2FA token.
        var jwt = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: $"{_options.Audience}.reg",
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: creds);

        return new GeneratedPendingRegistrationToken(
            Token: new JwtSecurityTokenHandler().WriteToken(jwt),
            ExpiresAt: expiresAt);
    }

    public PendingRegistrationData? ValidatePendingRegistrationToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token) ||
            string.IsNullOrWhiteSpace(_options.SigningKey) ||
            _options.SigningKey.Length < 32)
        {
            return null;
        }

        try
        {
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _options.Issuer,
                ValidateAudience = true,
                ValidAudience = $"{_options.Audience}.reg",
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(15)
            };

            var principal = handler.ValidateToken(token, parameters, out var validatedToken);
            if (validatedToken is not JwtSecurityToken jwtToken ||
                !string.Equals(jwtToken.Header.Alg, SecurityAlgorithms.HmacSha256, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (!string.Equals(principal.FindFirst("typ")?.Value, "pending_reg", StringComparison.Ordinal))
            {
                return null;
            }

            var fullName = principal.FindFirst("fn")?.Value;
            var username = principal.FindFirst("un")?.Value;
            var email = principal.FindFirst("em")?.Value;
            var pwdHash = principal.FindFirst("ph")?.Value;
            var major = principal.FindFirst("mj")?.Value;
            var lang = principal.FindFirst("lg")?.Value == "ar" ? "ar" : "en";
            var otpHash = principal.FindFirst("oh")?.Value;

            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(pwdHash) ||
                string.IsNullOrWhiteSpace(otpHash))
            {
                return null;
            }

            return new PendingRegistrationData(fullName, username, email, pwdHash, major, lang, otpHash);
        }
        catch
        {
            return null;
        }
    }

    public string HashSecret(string rawValue)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawValue));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    public bool FixedTimeEquals(string a, string b)
    {
        var bytesA = Encoding.UTF8.GetBytes(a);
        var bytesB = Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(bytesA, bytesB);
    }
}
