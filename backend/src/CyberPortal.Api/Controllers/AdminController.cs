using System.Text;
using CyberPortal.Api.Authorization;
using CyberPortal.Api.Hubs;
using CyberPortal.Application.Admin;
using CyberPortal.Application.ChatAi;
using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Domain.Constants;
using CyberPortal.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace CyberPortal.Api.Controllers;

public sealed class AdminController(
    IAdminService adminService,
    ICurrentUserService currentUser,
    IHubContext<ChatHub> hubContext) : BaseApiController
{
    /// <summary>Gets aggregated portal analytics and anonymized password strength distribution.</summary>
    [HttpGet("dashboard/stats")]
    [HasPermission(PermissionCodes.DashboardStatsRead)]
    [ProducesResponseType(typeof(ApiResponse<AdminDashboardStatsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStats(CancellationToken ct)
    {
        return Ok(ApiResponse<AdminDashboardStatsDto>.Ok(await adminService.GetDashboardStatsAsync(ct)));
    }

    /// <summary>Lists registered accounts (sanitized — never exposes password hashes).</summary>
    [HttpGet("users")]
    [HasPermission(PermissionCodes.UsersRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AdminUserDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(ApiResponse<PagedResult<AdminUserDto>>.Ok(
            await adminService.GetUsersAsync(search, role, page, pageSize, ct)));
    }

    /// <summary>Lists all RBAC roles and their mapped permissions.</summary>
    [HttpGet("roles")]
    [HasPermission(PermissionCodes.UsersRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RoleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoles(CancellationToken ct)
    {
        return Ok(ApiResponse<IReadOnlyList<RoleDto>>.Ok(await adminService.GetRolesAsync(ct)));
    }

    /// <summary>Activates or deactivates a user account and revokes active tokens on deactivation.</summary>
    [HttpPatch("users/{userId:guid}/status")]
    [HasPermission(PermissionCodes.UsersManage)]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateUserStatus(
        Guid userId,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken ct)
    {
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var updated = await adminService.UpdateUserStatusAsync(userId, request.IsActive, actorId, ct);
        return Ok(ApiResponse<AdminUserDto>.Ok(updated, "User status updated."));
    }

    /// <summary>Replaces assigned RBAC roles for a user (audited).</summary>
    [HttpPut("users/{userId:guid}/roles")]
    [HasPermission(PermissionCodes.RolesManage)]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateUserRoles(
        Guid userId,
        [FromBody] UpdateUserRolesRequest request,
        CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var updated = await adminService.UpdateUserRolesAsync(userId, request.Roles, actorId, ct);
        return Ok(ApiResponse<AdminUserDto>.Ok(updated, "User roles updated."));
    }

    /// <summary>Permanently deletes a user account and its associated data (audited; cannot delete self or SuperAdmin).</summary>
    [HttpDelete("users/{userId:guid}")]
    [HasPermission(PermissionCodes.UsersManage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteUser(Guid userId, CancellationToken ct)
    {
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        await adminService.DeleteUserAsync(userId, actorId, ct);
        return Ok(ApiResponse<object>.Ok(new { deleted = true, userId }, "User deleted permanently."));
    }

    /// <summary>Lists all site conversations for owner oversight (logged in audit_logs).</summary>
    [HttpGet("conversations")]
    [HasPermission(PermissionCodes.ConversationsMonitor)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AdminConversationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllConversations(CancellationToken ct)
    {
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        return Ok(ApiResponse<IReadOnlyList<AdminConversationDto>>.Ok(
            await adminService.GetAllConversationsAsync(actorId, ct)));
    }

    /// <summary>Reads messages of a specific conversation as Site Owner (logged in audit_logs).</summary>
    [HttpGet("conversations/{conversationId:guid}/messages")]
    [HasPermission(PermissionCodes.ConversationsMonitor)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<MessageDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConversationMessages(Guid conversationId, CancellationToken ct)
    {
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        return Ok(ApiResponse<IReadOnlyList<MessageDto>>.Ok(
            await adminService.GetConversationMessagesAsync(conversationId, actorId, ct)));
    }

    /// <summary>Posts a message into a conversation as Site Owner and broadcasts via SignalR.</summary>
    [HttpPost("conversations/{conversationId:guid}/messages")]
    [HasPermission(PermissionCodes.ConversationsReplyAsAdmin)]
    [ProducesResponseType(typeof(ApiResponse<MessageDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> ReplyAsAdmin(
        Guid conversationId,
        [FromBody] SendMessageRequest request,
        CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var msg = await adminService.ReplyAsAdminAsync(conversationId, request.Body, actorId, ct);

        await hubContext.Clients.Group(ChatHub.GroupName(conversationId))
            .SendAsync("MessageReceived", msg, ct);

        return StatusCode(StatusCodes.Status201Created, ApiResponse<MessageDto>.Ok(msg, "Reply sent as Site Owner."));
    }

    /// <summary>Queries security audit logs with filtering and pagination.</summary>
    [HttpGet("audit-logs")]
    [HasPermission(PermissionCodes.AuditRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AuditLogDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] string? action,
        [FromQuery] Guid? actorUserId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken ct = default)
    {
        var query = new AuditLogQuery(action, actorUserId, from, to, page, pageSize);
        return Ok(ApiResponse<PagedResult<AuditLogDto>>.Ok(await adminService.GetAuditLogsAsync(query, ct)));
    }

    /// <summary>Exports a sanitized JSON snapshot (excludes password hashes, refresh tokens, and OTPs).</summary>
    [HttpGet("export/json")]
    [HasPermission(PermissionCodes.DbExport)]
    [Produces("application/json")]
    public async Task<IActionResult> ExportJson(CancellationToken ct)
    {
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var json = await adminService.ExportSafeDatabaseJsonAsync(actorId, ct);
        var fileName = $"cyber-portal-export-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json";
        return File(Encoding.UTF8.GetBytes(json), "application/json", fileName);
    }

    /// <summary>Lists incoming user requests to contact the Site Owner.</summary>
    [HttpGet("contact-requests")]
    [HasPermission(PermissionCodes.ConversationsMonitor)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<OwnerContactRequestDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetContactRequests([FromQuery] ContactRequestStatus? status, CancellationToken ct)
    {
        return Ok(ApiResponse<IReadOnlyList<OwnerContactRequestDto>>.Ok(
            await adminService.GetOwnerContactRequestsAsync(status, ct)));
    }

    /// <summary>Approves a user's contact request and opens their direct chat with the Owner.</summary>
    [HttpPost("contact-requests/{requestId:guid}/approve")]
    [HasPermission(PermissionCodes.ConversationsReplyAsAdmin)]
    [ProducesResponseType(typeof(ApiResponse<OwnerContactRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ApproveContactRequest(Guid requestId, CancellationToken ct)
    {
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var res = await adminService.ApproveOwnerContactRequestAsync(requestId, actorId, ct);
        return Ok(ApiResponse<OwnerContactRequestDto>.Ok(res, "Contact request approved and chat opened."));
    }

    /// <summary>Rejects a user's contact request to the Site Owner.</summary>
    [HttpPost("contact-requests/{requestId:guid}/reject")]
    [HasPermission(PermissionCodes.ConversationsReplyAsAdmin)]
    [ProducesResponseType(typeof(ApiResponse<OwnerContactRequestDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RejectContactRequest(Guid requestId, CancellationToken ct)
    {
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var res = await adminService.RejectOwnerContactRequestAsync(requestId, actorId, ct);
        return Ok(ApiResponse<OwnerContactRequestDto>.Ok(res, "Contact request rejected."));
    }
}
