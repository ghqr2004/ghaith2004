using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Application.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberPortal.Api.Controllers;

[Authorize]
public sealed class UsersController(
    IUserProfileService profileService,
    ICurrentUserService currentUser) : BaseApiController
{
    /// <summary>Gets the current user's profile and personal progress summary.</summary>
    [HttpGet("me/profile")]
    [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyProfile(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        return Ok(ApiResponse<UserProfileDto>.Ok(await profileService.GetMyProfileAsync(userId, ct)));
    }

    /// <summary>Updates the current user's editable profile fields.</summary>
    [HttpPatch("me/profile")]
    [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateProfileRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var updated = await profileService.UpdateMyProfileAsync(userId, request, ct);
        return Ok(ApiResponse<UserProfileDto>.Ok(updated, "Profile updated."));
    }

    /// <summary>Safely verifies whether a @username exists before starting a direct chat (no email exposed).</summary>
    [HttpGet("lookup")]
    [ProducesResponseType(typeof(ApiResponse<UserLookupDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Lookup([FromQuery] string username, CancellationToken ct)
    {
        return Ok(ApiResponse<UserLookupDto>.Ok(await profileService.LookupByUsernameAsync(username, ct)));
    }
}
