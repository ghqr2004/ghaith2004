using CyberPortal.Api.Authorization;
using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Application.Core;
using CyberPortal.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberPortal.Api.Controllers;

public sealed class ScamsController(
    IScamService scamService,
    ICurrentUserService currentUser) : BaseApiController
{
    /// <summary>Lists all phishing guide and FAQ categories with published article counts.</summary>
    [HttpGet("categories")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ScamCategoryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories(CancellationToken ct)
    {
        return Ok(ApiResponse<IReadOnlyList<ScamCategoryDto>>.Ok(await scamService.GetCategoriesAsync(ct)));
    }

    /// <summary>Searches, filters, and paginates phishing guides and FAQs.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ScamArticleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetArticles(
        [FromQuery] string? category,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var canSeeDrafts = currentUser.HasPermission(PermissionCodes.ScamsWrite) ||
                           currentUser.Roles.Contains(RoleNames.SuperAdmin, StringComparer.OrdinalIgnoreCase);

        var result = await scamService.GetArticlesAsync(
            new ScamQuery(category, search, page, pageSize, IncludeUnpublished: canSeeDrafts), ct);
        return Ok(ApiResponse<PagedResult<ScamArticleDto>>.Ok(result));
    }

    /// <summary>Gets a single phishing guide or FAQ by ID.</summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<ScamArticleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var canSeeDrafts = currentUser.HasPermission(PermissionCodes.ScamsWrite) ||
                           currentUser.Roles.Contains(RoleNames.SuperAdmin, StringComparer.OrdinalIgnoreCase);

        return Ok(ApiResponse<ScamArticleDto>.Ok(await scamService.GetArticleByIdAsync(id, canSeeDrafts, ct)));
    }

    /// <summary>Creates a new phishing guide or FAQ article (Moderator / SuperAdmin).</summary>
    [HttpPost]
    [HasPermission(PermissionCodes.ScamsWrite)]
    [ProducesResponseType(typeof(ApiResponse<ScamArticleDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] SaveScamArticleRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var created = await scamService.CreateArticleAsync(request, actorId, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<ScamArticleDto>.Ok(created, "Guide created."));
    }

    /// <summary>Updates a phishing guide or FAQ article (Moderator / SuperAdmin).</summary>
    [HttpPut("{id:guid}")]
    [HasPermission(PermissionCodes.ScamsWrite)]
    [ProducesResponseType(typeof(ApiResponse<ScamArticleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveScamArticleRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var updated = await scamService.UpdateArticleAsync(id, request, actorId, ct);
        return Ok(ApiResponse<ScamArticleDto>.Ok(updated, "Guide updated."));
    }

    /// <summary>Deletes a phishing guide or FAQ article (Moderator / SuperAdmin).</summary>
    [HttpDelete("{id:guid}")]
    [HasPermission(PermissionCodes.ScamsWrite)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        await scamService.DeleteArticleAsync(id, actorId, ct);
        return Ok(ApiResponse<object>.Ok(new { deleted = true }, "Guide deleted."));
    }
}
