using CyberPortal.Api.Authorization;
using CyberPortal.Application.ChatAi;
using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberPortal.Api.Controllers;

public sealed class AiController(
    IAiAssistantService aiService,
    ICurrentUserService currentUser) : BaseApiController
{
    /// <summary>Creates a new persistent AI chat session for the signed-in user.</summary>
    [HttpPost("sessions")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<AiSessionDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateSession([FromQuery] string? title, CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var session = await aiService.CreateSessionAsync(userId, title, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<AiSessionDto>.Ok(session));
    }

    /// <summary>Lists the signed-in user's saved AI chat sessions.</summary>
    [HttpGet("sessions")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AiSessionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        return Ok(ApiResponse<IReadOnlyList<AiSessionDto>>.Ok(await aiService.GetMySessionsAsync(userId, ct)));
    }

    /// <summary>Gets all messages inside a saved AI session owned by the signed-in user.</summary>
    [HttpGet("sessions/{sessionId:guid}/messages")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AiMessageDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessionMessages(Guid sessionId, CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        return Ok(ApiResponse<IReadOnlyList<AiMessageDto>>.Ok(await aiService.GetSessionMessagesAsync(sessionId, userId, ct)));
    }

    /// <summary>Deletes a saved AI chat session owned by the signed-in user.</summary>
    [HttpDelete("sessions/{sessionId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteSession(Guid sessionId, CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        await aiService.DeleteSessionAsync(sessionId, userId, ct);
        return Ok(ApiResponse<object>.Ok(new { deleted = true }, "Session deleted."));
    }

    /// <summary>Sends a question to Cyber AI (PostgreSQL knowledge base). Persists history when signed in.</summary>
    [HttpPost("chat")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<AiChatResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Chat([FromBody] AiChatRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var result = await aiService.ChatAsync(request, currentUser.UserId, ct);
        return Ok(ApiResponse<AiChatResponse>.Ok(result));
    }

    // ---- AI Knowledge Base Management (Moderator / SuperAdmin) ----
    /// <summary>Lists all AI knowledge entries (Moderator / SuperAdmin).</summary>
    [HttpGet("knowledge")]
    [HasPermission(PermissionCodes.AiKnowledgeWrite)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AiKnowledgeEntryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetKnowledge(CancellationToken ct)
    {
        return Ok(ApiResponse<IReadOnlyList<AiKnowledgeEntryDto>>.Ok(await aiService.GetKnowledgeEntriesAsync(ct)));
    }

    /// <summary>Creates a new AI knowledge entry (Moderator / SuperAdmin).</summary>
    [HttpPost("knowledge")]
    [HasPermission(PermissionCodes.AiKnowledgeWrite)]
    [ProducesResponseType(typeof(ApiResponse<AiKnowledgeEntryDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateKnowledge([FromBody] SaveAiKnowledgeRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var created = await aiService.CreateKnowledgeEntryAsync(request, actorId, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<AiKnowledgeEntryDto>.Ok(created, "Knowledge entry created."));
    }

    /// <summary>Updates an AI knowledge entry (Moderator / SuperAdmin).</summary>
    [HttpPut("knowledge/{id:guid}")]
    [HasPermission(PermissionCodes.AiKnowledgeWrite)]
    [ProducesResponseType(typeof(ApiResponse<AiKnowledgeEntryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateKnowledge(Guid id, [FromBody] SaveAiKnowledgeRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var updated = await aiService.UpdateKnowledgeEntryAsync(id, request, actorId, ct);
        return Ok(ApiResponse<AiKnowledgeEntryDto>.Ok(updated, "Knowledge entry updated."));
    }

    /// <summary>Deletes an AI knowledge entry (Moderator / SuperAdmin).</summary>
    [HttpDelete("knowledge/{id:guid}")]
    [HasPermission(PermissionCodes.AiKnowledgeWrite)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteKnowledge(Guid id, CancellationToken ct)
    {
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        await aiService.DeleteKnowledgeEntryAsync(id, actorId, ct);
        return Ok(ApiResponse<object>.Ok(new { deleted = true }, "Knowledge entry deleted."));
    }
}
