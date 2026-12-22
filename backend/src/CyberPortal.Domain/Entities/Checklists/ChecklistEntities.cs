using CyberPortal.Domain.Common;
using CyberPortal.Domain.Entities.Identity;

namespace CyberPortal.Domain.Entities.Checklists;

public sealed class ChecklistCategory : BaseEntity
{
    public string Slug { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string TitleAr { get; set; } = string.Empty;
    public string TabLabelEn { get; set; } = string.Empty;
    public string TabLabelAr { get; set; } = string.Empty;
    public int PageNumber { get; set; }
    public int SortOrder { get; set; }

    public ICollection<ChecklistItem> Items { get; set; } = new List<ChecklistItem>();
}

public sealed class ChecklistItem : BaseEntity
{
    public Guid CategoryId { get; set; }
    public ChecklistCategory Category { get; set; } = null!;

    public string Code { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string TitleAr { get; set; } = string.Empty;
    public string DescEn { get; set; } = string.Empty;
    public string DescAr { get; set; } = string.Empty;
    public int SeverityWeight { get; set; } = 1; // 1 = standard, 2 = important, 3 = critical
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<UserChecklistProgress> UserProgress { get; set; } = new List<UserChecklistProgress>();
}

public sealed class UserChecklistProgress
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid ItemId { get; set; }
    public ChecklistItem Item { get; set; } = null!;

    public bool IsCompleted { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
