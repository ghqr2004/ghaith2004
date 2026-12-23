using System.Text.Json;
using CyberPortal.Application.Admin;
using CyberPortal.Application.ChatAi;
using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Domain.Constants;
using CyberPortal.Domain.Entities.Chat;
using CyberPortal.Domain.Entities.Identity;
using CyberPortal.Domain.Enums;
using CyberPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberPortal.Infrastructure.Services;

public sealed class AdminService(
    AppDbContext db,
    IAuditLogger auditLogger) : IAdminService
{
    private static readonly JsonSerializerOptions PrettyJson = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<AdminDashboardStatsDto> GetDashboardStatsAsync(CancellationToken ct = default)
    {
        var totalUsers = await db.Users.AsNoTracking().CountAsync(ct);
        var verifiedUsers = await db.Users.AsNoTracking().CountAsync(u => u.IsEmailVerified, ct);
        var activeUsers = await db.Users.AsNoTracking().CountAsync(u => u.IsActive, ct);

        var totalConversations = await db.Conversations.AsNoTracking().CountAsync(ct);
        var totalMessages = await db.Messages.AsNoTracking().CountAsync(m => !m.IsDeleted, ct);

        var totalAttempts = await db.QuizAttempts.AsNoTracking().CountAsync(ct);
        var avgQuiz = totalAttempts == 0
            ? 0.0
            : Math.Round((double)await db.QuizAttempts.AsNoTracking().AverageAsync(a => a.Percentage, ct), 1);

        var activeChecklistItems = await db.ChecklistItems.AsNoTracking().CountAsync(i => i.IsActive, ct);
        var avgChecklist = 0.0;
        if (totalUsers > 0 && activeChecklistItems > 0)
        {
            var totalCompletedRows = await db.UserChecklistProgress.AsNoTracking().CountAsync(p => p.IsCompleted, ct);
            avgChecklist = Math.Round(totalCompletedRows * 100.0 / (totalUsers * activeChecklistItems), 1);
        }

        var totalAiSessions = await db.AiSessions.AsNoTracking().CountAsync(ct);
        var totalAiMessages = await db.AiMessages.AsNoTracking().CountAsync(ct);
        var publishedScams = await db.ScamArticles.AsNoTracking().CountAsync(a => a.IsPublished, ct);

        var totalPwdChecks = await db.PasswordAuditStats.AsNoTracking().CountAsync(ct);
        var avgEntropy = totalPwdChecks == 0
            ? 0.0
            : Math.Round(await db.PasswordAuditStats.AsNoTracking().AverageAsync(s => s.EntropyBits, ct), 1);

        var groupedPwd = await db.PasswordAuditStats
            .AsNoTracking()
            .GroupBy(s => s.StrengthLevel)
            .Select(g => new { Level = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int CountLevel(PasswordStrengthLevel lvl) =>
            groupedPwd.FirstOrDefault(x => x.Level == lvl)?.Count ?? 0;

        return new AdminDashboardStatsDto(
            totalUsers, verifiedUsers, activeUsers,
            totalConversations, totalMessages,
            totalAttempts, avgQuiz, avgChecklist,
            totalAiSessions, totalAiMessages, publishedScams,
            totalPwdChecks, avgEntropy,
            new PasswordDistributionDto(
                CountLevel(PasswordStrengthLevel.VeryWeak),
                CountLevel(PasswordStrengthLevel.Fair),
                CountLevel(PasswordStrengthLevel.Strong),
                CountLevel(PasswordStrengthLevel.Excellent)));
    }

    public async Task<PagedResult<AdminUserDto>> GetUsersAsync(
        string? search,
        string? role,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var p = Math.Max(1, page);
        var ps = Math.Clamp(pageSize, 1, 100);

        var q = db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            q = q.Where(u =>
                EF.Functions.ILike(u.FullName, pattern) ||
                EF.Functions.ILike(u.Username, pattern) ||
                EF.Functions.ILike(u.Email, pattern));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            var rName = role.Trim();
            q = q.Where(u => u.UserRoles.Any(ur => ur.Role.Name == rName));
        }

        var total = await q.CountAsync(ct);
        var users = await q
            .OrderByDescending(u => u.CreatedAt)
            .Skip((p - 1) * ps)
            .Take(ps)
            .ToListAsync(ct);

        var items = users.Select(MapAdminUser).ToList();
        return new PagedResult<AdminUserDto>(items, p, ps, total);
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct = default)
    {
        var roles = await db.Roles
            .AsNoTracking()
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .OrderBy(r => r.Name)
            .ToListAsync(ct);

        return roles.Select(r => new RoleDto(
            r.Id, r.Name, r.DisplayNameEn, r.DisplayNameAr,
            r.RolePermissions.Select(rp => rp.Permission.Code).OrderBy(c => c).ToArray())).ToList();
    }

    public async Task<AdminUserDto> UpdateUserStatusAsync(
        Guid targetUserId,
        bool isActive,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        if (targetUserId == actorUserId && !isActive)
        {
            throw new BadRequestException(
                "You cannot deactivate your own account.",
                "لا يمكنك تعطيل حسابك الشخصي.");
        }

        var user = await db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == targetUserId, ct)
            ?? throw new NotFoundAppException("User not found.", "المستخدم غير موجود.");

        user.IsActive = isActive;

        if (!isActive)
        {
            var activeTokens = await db.RefreshTokens
                .Where(rt => rt.UserId == targetUserId && rt.RevokedAt == null)
                .ToListAsync(ct);
            var now = DateTimeOffset.UtcNow;
            foreach (var rt in activeTokens) rt.RevokedAt = now;
        }

        await db.SaveChangesAsync(ct);
        await auditLogger.LogAsync(
            isActive ? "ADMIN_USER_ACTIVATED" : "ADMIN_USER_DEACTIVATED",
            "User", targetUserId.ToString(), actorUserId,
            new { user.Username }, ct);

        return MapAdminUser(user);
    }

    public async Task<AdminUserDto> UpdateUserRolesAsync(
        Guid targetUserId,
        IReadOnlyList<string> roleNames,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var user = await db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == targetUserId, ct)
            ?? throw new NotFoundAppException("User not found.", "المستخدم غير موجود.");

        var requested = roleNames
            .Select(r => r.Trim())
            .Where(r => !string.IsNullOrEmpty(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (targetUserId == actorUserId &&
            !requested.Contains(RoleNames.SuperAdmin, StringComparer.OrdinalIgnoreCase))
        {
            throw new BadRequestException(
                "You cannot remove SuperAdmin from your own account.",
                "لا يمكنك إزالة صلاحية مالك الموقع من حسابك.");
        }

        var dbRoles = await db.Roles.ToListAsync(ct);
        var matchedRoles = dbRoles
            .Where(r => requested.Contains(r.Name, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (matchedRoles.Count != requested.Count)
        {
            throw new BadRequestException(
                "One or more specified roles do not exist.",
                "أحد الأدوار المحددة غير موجود.");
        }

        db.UserRoles.RemoveRange(user.UserRoles);
        var now = DateTimeOffset.UtcNow;
        user.UserRoles = matchedRoles.Select(r => new UserRole
        {
            UserId = user.Id,
            RoleId = r.Id,
            Role = r,
            AssignedById = actorUserId,
            AssignedAt = now
        }).ToList();

        await db.SaveChangesAsync(ct);
        await auditLogger.LogAsync(
            "ADMIN_ROLES_UPDATED", "User", targetUserId.ToString(), actorUserId,
            new { user.Username, roles = matchedRoles.Select(r => r.Name).ToArray() }, ct);

        return MapAdminUser(user);
    }

    public async Task DeleteUserAsync(
        Guid targetUserId,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        if (targetUserId == actorUserId)
        {
            throw new BadRequestException(
                "You cannot delete your own account.",
                "لا يمكنك حذف حسابك الشخصي.");
        }

        var user = await db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == targetUserId, ct)
            ?? throw new NotFoundAppException("User not found.", "المستخدم غير موجود.");

        if (user.UserRoles.Any(ur => string.Equals(ur.Role.Name, RoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ForbiddenAppException(
                "SuperAdmin accounts cannot be deleted directly.",
                "لا يمكن حذف حساب مالك الموقع (SuperAdmin) مباشرة.");
        }

        var deletedUsername = user.Username;
        var deletedEmail = user.Email;
        var deletedFullName = user.FullName;

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            // Direct chats are 1-on-1; remove conversations involving this user and any messages they authored
            // (messages.sender_id uses ON DELETE RESTRICT in PostgreSQL).
            var convIds = await db.ConversationParticipants
                .Where(p => p.UserId == targetUserId)
                .Select(p => p.ConversationId)
                .Distinct()
                .ToListAsync(ct);

            var authoredMessages = await db.Messages
                .Where(m => m.SenderId == targetUserId)
                .ToListAsync(ct);
            if (authoredMessages.Count > 0)
            {
                db.Messages.RemoveRange(authoredMessages);
                await db.SaveChangesAsync(ct);
            }

            if (convIds.Count > 0)
            {
                var convs = await db.Conversations
                    .Where(c => convIds.Contains(c.Id))
                    .ToListAsync(ct);
                if (convs.Count > 0)
                {
                    db.Conversations.RemoveRange(convs);
                    await db.SaveChangesAsync(ct);
                }
            }

            db.Users.Remove(user);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        await auditLogger.LogAsync(
            "ADMIN_USER_DELETED", "User", targetUserId.ToString(), actorUserId,
            new { deletedUsername, deletedEmail, deletedFullName }, ct);
    }

    public async Task<IReadOnlyList<AdminConversationDto>> GetAllConversationsAsync(Guid actorUserId, CancellationToken ct = default)
    {
        var conversations = await db.Conversations
            .AsNoTracking()
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
            .OrderByDescending(c => c.LastMessageAt ?? c.CreatedAt)
            .ToListAsync(ct);

        var counts = await db.Messages
            .AsNoTracking()
            .GroupBy(m => m.ConversationId)
            .Select(g => new { ConvId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ConvId, x => x.Count, ct);

        await auditLogger.LogAsync("OWNER_LIST_CONVERSATIONS", "Conversation", null, actorUserId, null, ct);

        return conversations.Select(c => new AdminConversationDto(
            c.Id,
            c.PairKey,
            c.Participants.Select(p => p.User.Username).OrderBy(u => u).ToArray(),
            counts.GetValueOrDefault(c.Id, 0),
            c.LastMessageAt,
            c.CreatedAt)).ToList();
    }

    public async Task<IReadOnlyList<MessageDto>> GetConversationMessagesAsync(
        Guid conversationId,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var exists = await db.Conversations.AsNoTracking().AnyAsync(c => c.Id == conversationId, ct);
        if (!exists)
            throw new NotFoundAppException("Conversation not found.", "المحادثة غير موجودة.");

        var messages = await db.Messages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .Include(m => m.Sender)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(ct);

        await auditLogger.LogAsync(
            "OWNER_VIEW_CONVERSATION", "Conversation", conversationId.ToString(), actorUserId, null, ct);

        return messages.Select(m => new MessageDto(
            m.Id, m.ConversationId, m.SenderId, m.Sender.Username,
            m.MessageType, m.IsDeleted ? "[deleted]" : m.Body,
            m.IsDeleted, m.CreatedAt)).ToList();
    }

    public async Task<MessageDto> ReplyAsAdminAsync(
        Guid conversationId,
        string body,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var conv = await db.Conversations.FirstOrDefaultAsync(c => c.Id == conversationId, ct)
            ?? throw new NotFoundAppException("Conversation not found.", "المحادثة غير موجودة.");

        var now = DateTimeOffset.UtcNow;
        var msg = new Message
        {
            ConversationId = conversationId,
            SenderId = actorUserId,
            MessageType = MessageType.SystemNotice,
            Body = body.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Messages.Add(msg);
        conv.LastMessageAt = now;
        await db.SaveChangesAsync(ct);

        var senderUsername = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == actorUserId)
            .Select(u => u.Username)
            .FirstAsync(ct);

        await auditLogger.LogAsync(
            "OWNER_REPLY_CONVERSATION", "Conversation", conversationId.ToString(), actorUserId,
            new { messageId = msg.Id }, ct);

        return new MessageDto(msg.Id, msg.ConversationId, msg.SenderId, senderUsername, msg.MessageType, msg.Body, msg.IsDeleted, msg.CreatedAt);
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(AuditLogQuery query, CancellationToken ct = default)
    {
        var p = Math.Max(1, query.Page);
        var ps = Math.Clamp(query.PageSize, 1, 100);

        var q = db.AuditLogs
            .AsNoTracking()
            .Include(a => a.ActorUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            var pattern = $"%{query.Action.Trim()}%";
            q = q.Where(a => EF.Functions.ILike(a.Action, pattern));
        }
        if (query.ActorUserId.HasValue)
            q = q.Where(a => a.ActorUserId == query.ActorUserId.Value);
        if (query.From.HasValue)
            q = q.Where(a => a.CreatedAt >= query.From.Value);
        if (query.To.HasValue)
            q = q.Where(a => a.CreatedAt <= query.To.Value);

        var total = await q.CountAsync(ct);
        var rows = await q
            .OrderByDescending(a => a.CreatedAt)
            .Skip((p - 1) * ps)
            .Take(ps)
            .Select(a => new AuditLogDto(
                a.Id, a.ActorUserId,
                a.ActorUser != null ? a.ActorUser.Username : null,
                a.Action, a.EntityType, a.EntityId, a.IpAddress, a.MetadataJson, a.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<AuditLogDto>(rows, p, ps, total);
    }

    public async Task<string> ExportSafeDatabaseJsonAsync(Guid actorUserId, CancellationToken ct = default)
    {
        // Security: NEVER export password_hash, refresh_tokens, or otp_codes!
        var snapshot = new
        {
            exportedAtUtc = DateTimeOffset.UtcNow,
            notice = "Sanitized export: password hashes, refresh tokens, and OTP secrets are excluded.",
            users = await db.Users.AsNoTracking()
                .Select(u => new { u.Id, u.FullName, u.Username, u.Email, u.Major, u.PreferredLang, u.IsEmailVerified, u.IsActive, u.CreatedAt })
                .ToListAsync(ct),
            conversations = await db.Conversations.AsNoTracking()
                .Select(c => new
                {
                    c.Id,
                    c.PairKey,
                    participants = c.Participants.Select(p => p.User.Username).ToList(),
                    messages = c.Messages.OrderBy(m => m.CreatedAt)
                        .Select(m => new { m.Id, sender = m.Sender.Username, m.MessageType, body = m.IsDeleted ? "[deleted]" : m.Body, m.CreatedAt })
                        .ToList()
                })
                .ToListAsync(ct),
            scamArticles = await db.ScamArticles.AsNoTracking()
                .Select(a => new { a.Id, category = a.Category.Slug, a.TitleEn, a.TitleAr, a.Severity, a.IsPublished })
                .ToListAsync(ct),
            quizAttemptsCount = await db.QuizAttempts.AsNoTracking().CountAsync(ct),
            passwordStatsCount = await db.PasswordAuditStats.AsNoTracking().CountAsync(ct)
        };

        await auditLogger.LogAsync("DB_EXPORTED", "Database", null, actorUserId, null, ct);
        return JsonSerializer.Serialize(snapshot, PrettyJson);
    }

    public async Task<IReadOnlyList<OwnerContactRequestDto>> GetOwnerContactRequestsAsync(
        ContactRequestStatus? status,
        CancellationToken ct = default)
    {
        var q = db.OwnerContactRequests
            .AsNoTracking()
            .Include(r => r.Requester)
            .AsQueryable();

        if (status.HasValue)
            q = q.Where(r => r.Status == status.Value);

        var rows = await q
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        return rows.Select(r => new OwnerContactRequestDto(
            r.Id, r.RequesterId, r.Requester.Username, r.Requester.FullName,
            r.Reason, r.Status, r.ConversationId, r.CreatedAt, r.ReviewedAt)).ToList();
    }

    public async Task<OwnerContactRequestDto> ApproveOwnerContactRequestAsync(
        Guid requestId,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var req = await db.OwnerContactRequests
            .Include(r => r.Requester)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new NotFoundAppException("Contact request not found.", "طلب التواصل غير موجود.");

        // Ensure a single direct conversation between Owner and Requester exists
        var sa = actorUserId.ToString("D");
        var sb = req.RequesterId.ToString("D");
        var pairKey = string.CompareOrdinal(sa, sb) < 0 ? $"{sa}:{sb}" : $"{sb}:{sa}";

        var conv = await db.Conversations.FirstOrDefaultAsync(c => c.PairKey == pairKey, ct);
        if (conv is null)
        {
            conv = new Conversation
            {
                PairKey = pairKey,
                Participants =
                [
                    new ConversationParticipant { UserId = actorUserId },
                    new ConversationParticipant { UserId = req.RequesterId }
                ]
            };
            db.Conversations.Add(conv);
            await db.SaveChangesAsync(ct);
        }

        var now = DateTimeOffset.UtcNow;
        if (req.Status != ContactRequestStatus.Approved)
        {
            req.Status = ContactRequestStatus.Approved;
            req.ReviewedById = actorUserId;
            req.ReviewedAt = now;
            req.ConversationId = conv.Id;

            db.Messages.Add(new Message
            {
                ConversationId = conv.Id,
                SenderId = actorUserId,
                MessageType = MessageType.SystemNotice,
                Body = "✅ تمت الموافقة على طلب التواصل مع المالك. يمكنك الآن إرسال رسالتك هنا. | Your request to contact the Site Owner has been approved. You may now send messages here.",
                CreatedAt = now,
                UpdatedAt = now
            });
            conv.LastMessageAt = now;
            await db.SaveChangesAsync(ct);
        }

        await auditLogger.LogAsync(
            "OWNER_REQUEST_APPROVED", "OwnerContactRequest", req.Id.ToString(), actorUserId,
            new { requester = req.Requester.Username, conversationId = conv.Id }, ct);

        return new OwnerContactRequestDto(
            req.Id, req.RequesterId, req.Requester.Username, req.Requester.FullName,
            req.Reason, req.Status, req.ConversationId, req.CreatedAt, req.ReviewedAt);
    }

    public async Task<OwnerContactRequestDto> RejectOwnerContactRequestAsync(
        Guid requestId,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var req = await db.OwnerContactRequests
            .Include(r => r.Requester)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new NotFoundAppException("Contact request not found.", "طلب التواصل غير موجود.");

        req.Status = ContactRequestStatus.Rejected;
        req.ReviewedById = actorUserId;
        req.ReviewedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        await auditLogger.LogAsync(
            "OWNER_REQUEST_REJECTED", "OwnerContactRequest", req.Id.ToString(), actorUserId,
            new { requester = req.Requester.Username }, ct);

        return new OwnerContactRequestDto(
            req.Id, req.RequesterId, req.Requester.Username, req.Requester.FullName,
            req.Reason, req.Status, req.ConversationId, req.CreatedAt, req.ReviewedAt);
    }

    private static AdminUserDto MapAdminUser(User u) =>
        new(
            u.Id, u.FullName, u.Username, u.Email, u.Major, u.PreferredLang,
            u.IsEmailVerified, u.IsActive,
            u.UserRoles.Select(ur => ur.Role.Name).OrderBy(n => n).ToArray(),
            u.LastLoginAt, u.CreatedAt);
}
