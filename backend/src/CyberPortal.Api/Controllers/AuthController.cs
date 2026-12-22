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
            StatusCodes.Status201Created,
            ApiResponse<RegisterResponse>.Ok(result, "Account created. Please verify with the 6-digit OTP code."));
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

    /// <summary>Re-issues a fresh 6-digit verification OTP code (enumeration-safe).</summary>
    [HttpPost("resend-otp")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResendOtp([FromBody] ResendOtpRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var demoOtp = await authService.ResendOtpAsync(request, ct);
        return Ok(ApiResponse<object>.Ok(
            new { demoOtpCode = demoOtp },
            "If the account exists and is unverified, a new verification code has been generated."));
    }

    /// <summary>Signs in with email or @username and password. Issues JWT (15m) + Refresh Token (7d).</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-strict")]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var result = await authService.LoginAsync(request, ct);
        return Ok(ApiResponse<AuthResponse>.Ok(result, "Signed in successfully."));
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
}
