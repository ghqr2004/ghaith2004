using CyberPortal.Api.Authorization;
using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Application.Core;
using CyberPortal.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberPortal.Api.Controllers;

public sealed class ChecklistsController(
    IChecklistService checklistService,
    ICurrentUserService currentUser) : BaseApiController
{
    /// <summary>Gets all 3 checklist pages/categories and items (includes completion flags when signed in).</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ChecklistCategoryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var data = await checklistService.GetAllAsync(currentUser.UserId, ct);
        return Ok(ApiResponse<IReadOnlyList<ChecklistCategoryDto>>.Ok(data));
    }

    /// <summary>Gets overall, weighted, and per-page completion percentages for the signed-in user.</summary>
    [HttpGet("progress")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<ChecklistProgressDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProgress(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        return Ok(ApiResponse<ChecklistProgressDto>.Ok(await checklistService.GetProgressAsync(userId, ct)));
    }

    /// <summary>Toggles or sets a checklist item's completion state (idempotent).</summary>
    [HttpPut("items/{itemId:guid}/toggle")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<ChecklistProgressDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ToggleItem(Guid itemId, [FromBody] ToggleChecklistRequest? request, CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var progress = await checklistService.ToggleItemAsync(userId, itemId, request?.IsCompleted, ct);
        return Ok(ApiResponse<ChecklistProgressDto>.Ok(progress, "Checklist updated."));
    }

    /// <summary>Resets all checklist progress for the signed-in user.</summary>
    [HttpPost("reset")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<ChecklistProgressDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Reset(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var progress = await checklistService.ResetAsync(userId, ct);
        return Ok(ApiResponse<ChecklistProgressDto>.Ok(progress, "Checklist progress reset."));
    }

    /// <summary>Creates a new checklist item (Moderator / SuperAdmin).</summary>
    [HttpPost("items")]
    [HasPermission(PermissionCodes.ChecklistsWrite)]
    [ProducesResponseType(typeof(ApiResponse<ChecklistItemDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateItem([FromBody] CreateChecklistItemRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var created = await checklistService.CreateItemAsync(request, actorId, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<ChecklistItemDto>.Ok(created, "Checklist item created."));
    }

    /// <summary>Updates a checklist item (Moderator / SuperAdmin).</summary>
    [HttpPut("items/{itemId:guid}")]
    [HasPermission(PermissionCodes.ChecklistsWrite)]
    [ProducesResponseType(typeof(ApiResponse<ChecklistItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateItem(Guid itemId, [FromBody] UpdateChecklistItemRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var updated = await checklistService.UpdateItemAsync(itemId, request, actorId, ct);
        return Ok(ApiResponse<ChecklistItemDto>.Ok(updated, "Checklist item updated."));
    }

    /// <summary>Disables a checklist item (soft delete, Moderator / SuperAdmin).</summary>
    [HttpDelete("items/{itemId:guid}")]
    [HasPermission(PermissionCodes.ChecklistsWrite)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteItem(Guid itemId, CancellationToken ct)
    {
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        await checklistService.DeleteItemAsync(itemId, actorId, ct);
        return Ok(ApiResponse<object>.Ok(new { disabled = true }, "Checklist item disabled."));
    }
}
