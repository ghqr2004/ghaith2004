using CyberPortal.Application.Auth;
using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CyberPortal.Api.Controllers;

public sealed class AuthController(
    IAuthService authService,
    ICurrentUserService currentUser) : BaseApiController
{
    /// <summary>Registers a new Student account and generates a 6-digit verification OTP.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(typeof(ApiResponse<RegisterResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var result = await authService.RegisterAsync(request, ct);
        return StatusCode(
            StatusCodes.Status200OK,
            ApiResponse<RegisterResponse>.Ok(result, "Verification code sent. Your account will be created only after email confirmation."));
    }

    /// <summary>Verifies an account with its 6-digit OTP code and returns JWT + Refresh Token.</summary>
    [HttpPost("verify-otp")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var result = await authService.VerifyOtpAsync(request, ct);
        return Ok(ApiResponse<AuthResponse>.Ok(result, "Account verified and signed in."));
    }

    /// <summary>Re-issues a fresh 6-digit verification OTP code (supports pending registration tokens).</summary>
    [HttpPost("resend-otp")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResendOtp([FromBody] ResendOtpRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var result = await authService.ResendOtpAsync(request, ct);
        return Ok(ApiResponse<object>.Ok(
            new
            {
                demoOtpCode = result.DemoOtpCode,
                emailSent = result.EmailSent,
                registrationToken = result.RegistrationToken,
                expiresAt = result.ExpiresAt
            },
            "If the account exists and is unverified, a new verification code has been generated."));
    }

    /// <summary>Signs in with email or @username and password. Returns a 2FA challenge when enabled, or JWT + Refresh Token directly.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(typeof(ApiResponse<LoginChallengeResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var result = await authService.LoginAsync(request, ct);
        var msg = result.RequiresTwoFactor
            ? "Two-factor verification code required to complete sign-in."
            : "Signed in successfully.";
        return Ok(ApiResponse<LoginChallengeResponse>.Ok(result, msg));
    }

    /// <summary>Verifies the 6-digit login 2FA code using the short-lived challenge token and issues JWT + Refresh Token.</summary>
    [HttpPost("login/verify-2fa")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> VerifyLogin2Fa([FromBody] VerifyLogin2FaRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var result = await authService.VerifyLogin2FaAsync(request, ct);
        return Ok(ApiResponse<AuthResponse>.Ok(result, "Two-factor authentication verified. Signed in successfully."));
    }

    /// <summary>Re-issues a fresh 6-digit login 2FA code for an active challenge token.</summary>
    [HttpPost("login/resend-2fa")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(typeof(ApiResponse<LoginChallengeResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResendLogin2Fa([FromBody] ResendLogin2FaRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var result = await authService.ResendLogin2FaAsync(request, ct);
        return Ok(ApiResponse<LoginChallengeResponse>.Ok(result, "A new two-factor verification code has been generated."));
    }

    /// <summary>Rotates a Refresh Token and returns a new JWT + Refresh Token pair (with reuse detection).</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var result = await authService.RefreshAsync(request, ct);
        return Ok(ApiResponse<AuthResponse>.Ok(result, "Token refreshed successfully."));
    }

    /// <summary>Revokes the provided Refresh Token.</summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
    {
        await authService.LogoutAsync(request, ct);
        return Ok(ApiResponse<object>.Ok(new { loggedOut = true }, "Signed out."));
    }

    /// <summary>Revokes ALL active sessions for the currently authenticated user.</summary>
    [HttpPost("logout-all")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> LogoutAll(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        await authService.LogoutAllAsync(userId, ct);
        return Ok(ApiResponse<object>.Ok(new { revokedAll = true }, "All sessions revoked."));
    }

    /// <summary>Returns the current authenticated user's profile, roles, and permissions.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<CurrentUserDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var profile = await authService.GetCurrentUserAsync(userId, ct);
        return Ok(ApiResponse<CurrentUserDto>.Ok(profile));
    }

    /// <summary>Changes the authenticated user's password and revokes all active refresh tokens.</summary>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        await authService.ChangePasswordAsync(userId, request, ct);
        return Ok(ApiResponse<object>.Ok(new { changed = true }, "Password updated. Please sign in again on other devices."));
    }

    /// <summary>Lists the authenticated user's real active sessions/devices stored in refresh_tokens.</summary>
    [HttpGet("sessions")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ActiveSessionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveSessions(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var sessions = await authService.GetActiveSessionsAsync(userId, ct);
        return Ok(ApiResponse<IReadOnlyList<ActiveSessionDto>>.Ok(sessions));
    }

    /// <summary>Revokes one specific active session belonging to the authenticated user.</summary>
    [HttpDelete("sessions/{sessionId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RevokeSession(Guid sessionId, CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        await authService.RevokeSessionAsync(userId, sessionId, ct);
        return Ok(ApiResponse<object>.Ok(new { revoked = true, sessionId }, "Session revoked."));
    }
}
