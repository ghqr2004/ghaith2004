using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Application.Core;
using CyberPortal.Domain.Entities.Checklists;
using CyberPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberPortal.Infrastructure.Services;

public sealed class UserProfileService(
    AppDbContext db,
    IChecklistService checklistService) : IUserProfileService
{
    public async Task<UserProfileDto> GetMyProfileAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundAppException("User not found.", "المستخدم غير موجود.");

        var progress = await checklistService.GetProgressAsync(userId, ct);
        var bestQuizDec = await db.QuizAttempts
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .MaxAsync(a => (decimal?)a.Percentage, ct);
        var bestQuiz = bestQuizDec.HasValue ? (int?)Math.Round(bestQuizDec.Value) : null;

        var pwdChecks = await db.PasswordAuditStats
            .AsNoTracking()
            .CountAsync(s => s.UserId == userId, ct);

        return new UserProfileDto(
            user.Id,
            user.FullName,
            user.Username,
            user.Email,
            user.Major,
            user.PreferredLang,
            user.IsEmailVerified,
            user.UserRoles.Select(ur => ur.Role.Name).OrderBy(n => n).ToArray(),
            progress.Percent,
            bestQuiz,
            pwdChecks,
            user.CreatedAt);
    }

    public async Task<UserProfileDto> UpdateMyProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundAppException("User not found.", "المستخدم غير موجود.");

        user.FullName = request.FullName.Trim();
        user.Major = string.IsNullOrWhiteSpace(request.Major) ? null : request.Major.Trim();
        user.PreferredLang = request.PreferredLang == "ar" ? "ar" : "en";
        await db.SaveChangesAsync(ct);

        return await GetMyProfileAsync(userId, ct);
    }

    public async Task<UserLookupDto> LookupByUsernameAsync(string username, CancellationToken ct = default)
    {
        var normalized = "@" + (username ?? string.Empty).Trim().ToLowerInvariant().TrimStart('@');
        if (normalized.Length < 2)
        {
            throw new BadRequestException("Invalid @username.", "اسم المستخدم @username غير صالح.");
        }

        // Only expose public fields (never email, roles, or lockout status!)
        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Username == normalized && u.IsActive)
            .Select(u => new UserLookupDto(u.Id, u.Username, u.FullName))
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundAppException(
                $"No active account found for {normalized}.",
                $"لا يوجد حساب نشط باسم {normalized}.");

        return user;
    }
}

public sealed class ChecklistService(
    AppDbContext db,
    IAuditLogger auditLogger) : IChecklistService
{
    public async Task<IReadOnlyList<ChecklistCategoryDto>> GetAllAsync(Guid? userId, CancellationToken ct = default)
    {
        var categories = await db.ChecklistCategories
            .AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .Include(c => c.Items.Where(i => i.IsActive).OrderBy(i => i.SortOrder))
            .ToListAsync(ct);

        Dictionary<Guid, UserChecklistProgress> progressMap = [];
        if (userId.HasValue)
        {
            progressMap = await db.UserChecklistProgress
                .AsNoTracking()
                .Where(p => p.UserId == userId.Value)
                .ToDictionaryAsync(p => p.ItemId, ct);
        }

        return categories.Select(c => new ChecklistCategoryDto(
            c.Id,
            c.Slug,
            c.TitleEn,
            c.TitleAr,
            c.TabLabelEn,
            c.TabLabelAr,
            c.PageNumber,
            c.SortOrder,
            c.Items.Select(i =>
            {
                progressMap.TryGetValue(i.Id, out var p);
                return new ChecklistItemDto(
                    i.Id, i.Code, i.TitleEn, i.TitleAr, i.DescEn, i.DescAr,
                    i.SeverityWeight, i.SortOrder,
                    p?.IsCompleted ?? false, p?.CompletedAt);
            }).ToList()
        )).ToList();
    }

    public async Task<ChecklistProgressDto> GetProgressAsync(Guid userId, CancellationToken ct = default)
    {
        var categories = await db.ChecklistCategories
            .AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .Include(c => c.Items.Where(i => i.IsActive))
            .ToListAsync(ct);

        var completedIds = (await db.UserChecklistProgress
            .AsNoTracking()
            .Where(p => p.UserId == userId && p.IsCompleted)
            .Select(p => p.ItemId)
            .ToListAsync(ct)).ToHashSet();

        var catProgress = new List<CategoryProgressDto>();
        int totalItems = 0, totalCompleted = 0, totalWeight = 0, completedWeight = 0;

        foreach (var cat in categories)
        {
            var cTotal = cat.Items.Count;
            var cDone = cat.Items.Count(i => completedIds.Contains(i.Id));
            totalItems += cTotal;
            totalCompleted += cDone;
            totalWeight += cat.Items.Sum(i => i.SeverityWeight);
            completedWeight += cat.Items.Where(i => completedIds.Contains(i.Id)).Sum(i => i.SeverityWeight);

            catProgress.Add(new CategoryProgressDto(
                cat.Id, cat.Slug, cat.PageNumber, cDone, cTotal,
                cTotal == 0 ? 0 : (int)Math.Round(cDone * 100.0 / cTotal)));
        }

        return new ChecklistProgressDto(
            totalCompleted,
            totalItems,
            totalItems == 0 ? 0 : (int)Math.Round(totalCompleted * 100.0 / totalItems),
            totalWeight == 0 ? 0 : (int)Math.Round(completedWeight * 100.0 / totalWeight),
            catProgress);
    }

    public async Task<ChecklistProgressDto> ToggleItemAsync(
        Guid userId,
        Guid itemId,
        bool? isCompleted,
        CancellationToken ct = default)
    {
        var itemExists = await db.ChecklistItems.AnyAsync(i => i.Id == itemId && i.IsActive, ct);
        if (!itemExists)
            throw new NotFoundAppException("Checklist item not found.", "عنصر القائمة غير موجود.");

        var progress = await db.UserChecklistProgress
            .FirstOrDefaultAsync(p => p.UserId == userId && p.ItemId == itemId, ct);

        if (progress is null)
        {
            var nextState = isCompleted ?? true;
            db.UserChecklistProgress.Add(new UserChecklistProgress
            {
                UserId = userId,
                ItemId = itemId,
                IsCompleted = nextState,
                CompletedAt = nextState ? DateTimeOffset.UtcNow : null,
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }
        else
        {
            var nextState = isCompleted ?? !progress.IsCompleted;
            progress.IsCompleted = nextState;
            progress.CompletedAt = nextState ? DateTimeOffset.UtcNow : null;
            progress.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await db.SaveChangesAsync(ct);
        return await GetProgressAsync(userId, ct);
    }

    public async Task<ChecklistProgressDto> ResetAsync(Guid userId, CancellationToken ct = default)
    {
        var rows = await db.UserChecklistProgress
            .Where(p => p.UserId == userId)
            .ToListAsync(ct);

        db.UserChecklistProgress.RemoveRange(rows);
        await db.SaveChangesAsync(ct);
        return await GetProgressAsync(userId, ct);
    }

    public async Task<ChecklistItemDto> CreateItemAsync(
        CreateChecklistItemRequest request,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var catExists = await db.ChecklistCategories.AnyAsync(c => c.Id == request.CategoryId, ct);
        if (!catExists)
            throw new NotFoundAppException("Checklist category not found.", "فئة القائمة غير موجودة.");

        if (await db.ChecklistItems.AnyAsync(i => i.Code == request.Code, ct))
            throw new ConflictAppException("Item code already exists.", "رمز العنصر مستخدم مسبقاً.");

        var item = new ChecklistItem
        {
            CategoryId = request.CategoryId,
            Code = request.Code.Trim().ToLowerInvariant(),
            TitleEn = request.TitleEn.Trim(),
            TitleAr = request.TitleAr.Trim(),
            DescEn = request.DescEn.Trim(),
            DescAr = request.DescAr.Trim(),
            SeverityWeight = request.SeverityWeight,
            SortOrder = request.SortOrder,
            IsActive = true
        };
        db.ChecklistItems.Add(item);
        await db.SaveChangesAsync(ct);

        await auditLogger.LogAsync("CHECKLIST_ITEM_CREATED", "ChecklistItem", item.Id.ToString(), actorUserId, new { item.Code }, ct);
        return new ChecklistItemDto(item.Id, item.Code, item.TitleEn, item.TitleAr, item.DescEn, item.DescAr, item.SeverityWeight, item.SortOrder, false, null);
    }

    public async Task<ChecklistItemDto> UpdateItemAsync(
        Guid itemId,
        UpdateChecklistItemRequest request,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        var item = await db.ChecklistItems.FirstOrDefaultAsync(i => i.Id == itemId, ct)
            ?? throw new NotFoundAppException("Checklist item not found.", "عنصر القائمة غير موجود.");

        item.TitleEn = request.TitleEn.Trim();
        item.TitleAr = request.TitleAr.Trim();
        item.DescEn = request.DescEn.Trim();
        item.DescAr = request.DescAr.Trim();
        item.SeverityWeight = request.SeverityWeight;
        item.SortOrder = request.SortOrder;
        item.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);

        await auditLogger.LogAsync("CHECKLIST_ITEM_UPDATED", "ChecklistItem", item.Id.ToString(), actorUserId, new { item.Code, item.IsActive }, ct);
        return new ChecklistItemDto(item.Id, item.Code, item.TitleEn, item.TitleAr, item.DescEn, item.DescAr, item.SeverityWeight, item.SortOrder, false, null);
    }

    public async Task DeleteItemAsync(Guid itemId, Guid actorUserId, CancellationToken ct = default)
    {
        var item = await db.ChecklistItems.FirstOrDefaultAsync(i => i.Id == itemId, ct)
            ?? throw new NotFoundAppException("Checklist item not found.", "عنصر القائمة غير موجود.");

        item.IsActive = false;
        await db.SaveChangesAsync(ct);
        await auditLogger.LogAsync("CHECKLIST_ITEM_DISABLED", "ChecklistItem", item.Id.ToString(), actorUserId, new { item.Code }, ct);
    }
}
