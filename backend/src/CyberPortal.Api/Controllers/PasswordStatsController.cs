using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Application.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberPortal.Api.Controllers;

/// <summary>
/// Zero-knowledge password analyzer statistics. Raw password strings are NEVER accepted or stored.
/// </summary>
[Route("api/v1/password-stats")]
public sealed class PasswordStatsController(
    IPasswordStatsService statsService,
    ICurrentUserService currentUser) : BaseApiController
{
    /// <summary>Records anonymized password strength metrics (zero raw password data).</summary>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Record([FromBody] RecordPasswordStatRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        await statsService.RecordAsync(request, currentUser.UserId, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<object>.Ok(
            new { recorded = true, zeroKnowledge = true },
            "Anonymized password strength statistics recorded."));
    }

    /// <summary>Gets the signed-in user's personal anonymized password strength summary.</summary>
    [HttpGet("me/summary")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<PasswordStatSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMySummary(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        return Ok(ApiResponse<PasswordStatSummaryDto>.Ok(await statsService.GetMySummaryAsync(userId, ct)));
    }
}
