using CyberPortal.Domain.Common;
using CyberPortal.Domain.Entities.Identity;
using CyberPortal.Domain.Enums;

namespace CyberPortal.Domain.Entities.Scams;

public sealed class ScamCategory : BaseEntity
{
    public string Slug { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public int SortOrder { get; set; }

    public ICollection<ScamArticle> Articles { get; set; } = new List<ScamArticle>();
}

public sealed class ScamArticle : BaseEntity
{
    public Guid CategoryId { get; set; }
    public ScamCategory Category { get; set; } = null!;

    public string TagEn { get; set; } = string.Empty;
    public string TagAr { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string TitleAr { get; set; } = string.Empty;
    public string DescEn { get; set; } = string.Empty;
    public string DescAr { get; set; } = string.Empty;
    public string TipEn { get; set; } = string.Empty;
    public string TipAr { get; set; } = string.Empty;
    public ScamSeverity Severity { get; set; } = ScamSeverity.Medium;
    public bool IsPublished { get; set; } = true;

    public Guid? CreatedById { get; set; }
    public User? CreatedBy { get; set; }
}
