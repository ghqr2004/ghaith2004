using CyberPortal.Application.ChatAi;
using CyberPortal.Application.Common;
using CyberPortal.Domain.Enums;

namespace CyberPortal.Application.Admin;

public sealed record PasswordDistributionDto(
    int VeryWeak,
    int Fair,
    int Strong,
    int Excellent);

public sealed record AdminDashboardStatsDto(
    int TotalUsers,
    int VerifiedUsers,
    int ActiveUsers,
    int TotalConversations,
    int TotalMessages,
    int TotalQuizAttempts,
    double AverageQuizPercentage,
    double AverageChecklistPercentage,
    int TotalAiSessions,
    int TotalAiMessages,
    int PublishedScamArticles,
    int TotalPasswordChecks,
    double AveragePasswordEntropyBits,
    PasswordDistributionDto PasswordDistribution);

public sealed record AdminUserDto(
    Guid Id,
    string FullName,
    string Username,
    string Email,
    string? Major,
    string PreferredLang,
    bool IsEmailVerified,
    bool IsActive,
    IReadOnlyCollection<string> Roles,
    DateTimeOffset? LastLoginAt,
    DateTimeOffset CreatedAt);

public sealed record RoleDto(
    Guid Id,
    string Name,
    string DisplayNameEn,
    string DisplayNameAr,
    IReadOnlyCollection<string> Permissions);

public sealed record UpdateUserStatusRequest(bool IsActive);

public sealed record UpdateUserRolesRequest(IReadOnlyList<string> Roles);

public sealed record AdminConversationDto(
    Guid Id,
    string PairKey,
    IReadOnlyList<string> ParticipantUsernames,
    int MessageCount,
    DateTimeOffset? LastMessageAt,
    DateTimeOffset CreatedAt);

public sealed record AuditLogDto(
    Guid Id,
    Guid? ActorUserId,
    string? ActorUsername,
    string Action,
    string EntityType,
    string? EntityId,
    string? IpAddress,
    string? MetadataJson,
    DateTimeOffset CreatedAt);

public sealed record AuditLogQuery(
    string? Action = null,
    Guid? ActorUserId = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    int Page = 1,
    int PageSize = 30);

public interface IAdminService
{
    Task<AdminDashboardStatsDto> GetDashboardStatsAsync(CancellationToken ct = default);
    Task<PagedResult<AdminUserDto>> GetUsersAsync(string? search, string? role, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct = default);
    Task<AdminUserDto> UpdateUserStatusAsync(Guid targetUserId, bool isActive, Guid actorUserId, CancellationToken ct = default);
    Task<AdminUserDto> UpdateUserRolesAsync(Guid targetUserId, IReadOnlyList<string> roleNames, Guid actorUserId, CancellationToken ct = default);
    Task DeleteUserAsync(Guid targetUserId, Guid actorUserId, CancellationToken ct = default);
    Task<IReadOnlyList<AdminConversationDto>> GetAllConversationsAsync(Guid actorUserId, CancellationToken ct = default);
    Task<IReadOnlyList<MessageDto>> GetConversationMessagesAsync(Guid conversationId, Guid actorUserId, CancellationToken ct = default);
    Task<MessageDto> ReplyAsAdminAsync(Guid conversationId, string body, Guid actorUserId, CancellationToken ct = default);
    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(AuditLogQuery query, CancellationToken ct = default);
    Task<string> ExportSafeDatabaseJsonAsync(Guid actorUserId, CancellationToken ct = default);
    Task<IReadOnlyList<OwnerContactRequestDto>> GetOwnerContactRequestsAsync(ContactRequestStatus? status, CancellationToken ct = default);
    Task<OwnerContactRequestDto> ApproveOwnerContactRequestAsync(Guid requestId, Guid actorUserId, CancellationToken ct = default);
    Task<OwnerContactRequestDto> RejectOwnerContactRequestAsync(Guid requestId, Guid actorUserId, CancellationToken ct = default);
}
