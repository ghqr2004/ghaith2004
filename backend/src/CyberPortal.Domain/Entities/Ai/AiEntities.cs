using CyberPortal.Domain.Common;
using CyberPortal.Domain.Entities.Identity;
using CyberPortal.Domain.Enums;

namespace CyberPortal.Domain.Entities.Ai;

public sealed class AiKnowledgeEntry : BaseEntity
{
    public string IntentKey { get; set; } = string.Empty;
    public string KeywordsEn { get; set; } = string.Empty; // Pipe- or comma-separated keywords
    public string KeywordsAr { get; set; } = string.Empty;
    public string AnswerEn { get; set; } = string.Empty;
    public string AnswerAr { get; set; } = string.Empty;
    public string? RelatedPage { get; set; }
    public int Priority { get; set; } = 10;
    public bool IsActive { get; set; } = true;
}

public sealed class AiSession : BaseEntity
{
    public Guid? UserId { get; set; }
    public User? User { get; set; }

    public string Title { get; set; } = "New Chat";

    public ICollection<AiMessage> Messages { get; set; } = new List<AiMessage>();
}

public sealed class AiMessage : BaseEntity
{
    public Guid SessionId { get; set; }
    public AiSession Session { get; set; } = null!;

    public AiMessageRole Role { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? MatchedIntent { get; set; }
    public string Lang { get; set; } = "en";
}
