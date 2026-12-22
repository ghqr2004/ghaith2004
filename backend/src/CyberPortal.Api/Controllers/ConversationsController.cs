using CyberPortal.Api.Hubs;
using CyberPortal.Application.ChatAi;
using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace CyberPortal.Api.Controllers;

[Authorize]
public sealed class ConversationsController(
    IConversationService conversationService,
    ICurrentUserService currentUser,
    IHubContext<ChatHub> hubContext) : BaseApiController
{
    /// <summary>Lists all direct conversations for the signed-in user (private to participant).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ConversationSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyConversations(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        return Ok(ApiResponse<IReadOnlyList<ConversationSummaryDto>>.Ok(
            await conversationService.GetMyConversationsAsync(userId, ct)));
    }

    /// <summary>Starts or retrieves a direct conversation with a registered @username.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ConversationSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> StartOrGet([FromBody] StartConversationRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var conv = await conversationService.StartOrGetConversationAsync(userId, request.TargetUsername, ct);
        return Ok(ApiResponse<ConversationSummaryDto>.Ok(conv, "Direct conversation ready."));
    }

    /// <summary>Gets paginated messages in a conversation (strictly participant-only).</summary>
    [HttpGet("{conversationId:guid}/messages")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MessageDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMessages(
        Guid conversationId,
        [FromQuery] DateTimeOffset? before,
        [FromQuery] int limit = 40,
        CancellationToken ct = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var msgs = await conversationService.GetMessagesAsync(conversationId, userId, before, limit, ct);
        return Ok(ApiResponse<IReadOnlyList<MessageDto>>.Ok(msgs));
    }

    /// <summary>Sends a message and broadcasts it in real time via SignalR.</summary>
    [HttpPost("{conversationId:guid}/messages")]
    [ProducesResponseType(typeof(ApiResponse<MessageDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> SendMessage(
        Guid conversationId,
        [FromBody] SendMessageRequest request,
        CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var msg = await conversationService.SendMessageAsync(conversationId, userId, request.Body, ct);

        await hubContext.Clients.Group(ChatHub.GroupName(conversationId))
            .SendAsync("MessageReceived", msg, ct);

        return StatusCode(StatusCodes.Status201Created, ApiResponse<MessageDto>.Ok(msg, "Message sent."));
    }

    /// <summary>Shares the caller's server-computed checklist completion score into the conversation.</summary>
    [HttpPost("{conversationId:guid}/share-checklist-score")]
    [ProducesResponseType(typeof(ApiResponse<MessageDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> ShareScore(
        Guid conversationId,
        [FromBody] ShareScoreRequest? request,
        CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var msg = await conversationService.ShareChecklistScoreAsync(conversationId, userId, request?.Lang ?? "en", ct);

        await hubContext.Clients.Group(ChatHub.GroupName(conversationId))
            .SendAsync("MessageReceived", msg, ct);

        return StatusCode(StatusCodes.Status201Created, ApiResponse<MessageDto>.Ok(msg, "Checklist score shared."));
    }

    /// <summary>Marks messages in a conversation as read for the signed-in user.</summary>
    [HttpPost("{conversationId:guid}/read")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAsRead(Guid conversationId, CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        await conversationService.MarkAsReadAsync(conversationId, userId, ct);
        return Ok(ApiResponse<object>.Ok(new { markedRead = true }));
    }

    /// <summary>Soft-deletes a message owned by the signed-in user and notifies participants.</summary>
    [HttpDelete("{conversationId:guid}/messages/{messageId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteMessage(Guid conversationId, Guid messageId, CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        await conversationService.DeleteMessageAsync(conversationId, messageId, userId, ct);

        await hubContext.Clients.Group(ChatHub.GroupName(conversationId))
            .SendAsync("MessageDeleted", new { conversationId, messageId }, ct);

        return Ok(ApiResponse<object>.Ok(new { deleted = true }, "Message deleted."));
    }

    /// <summary>Submits a request to open direct messaging with the Site Owner.</summary>
    [HttpPost("request-owner")]
    [ProducesResponseType(typeof(ApiResponse<OwnerContactRequestDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> RequestOwner([FromBody] CreateOwnerContactRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var result = await conversationService.RequestOwnerContactAsync(userId, request.Reason, ct);
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<OwnerContactRequestDto>.Ok(result, "Contact request sent to the Site Owner."));
    }

    /// <summary>Gets the signed-in user's latest Site Owner contact request status.</summary>
    [HttpGet("my-owner-request")]
    [ProducesResponseType(typeof(ApiResponse<OwnerContactRequestDto?>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyOwnerRequest(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var result = await conversationService.GetMyOwnerContactRequestAsync(userId, ct);
        return Ok(ApiResponse<OwnerContactRequestDto?>.Ok(result));
    }
}
