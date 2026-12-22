using CyberPortal.Domain.Common;
using CyberPortal.Domain.Entities.Identity;
using CyberPortal.Domain.Enums;

namespace CyberPortal.Domain.Entities.PasswordStats;

/// <summary>
/// Privacy-preserving metadata ONLY. Raw passwords must NEVER be stored or transmitted.
/// </summary>
public sealed class PasswordAuditStat : BaseEntity
{
    public Guid? UserId { get; set; }
    public User? User { get; set; }

    public int Length { get; set; }
    public int EntropyBits { get; set; }
    public PasswordStrengthLevel StrengthLevel { get; set; }
    public bool HasUpper { get; set; }
    public bool HasLower { get; set; }
    public bool HasDigit { get; set; }
    public bool HasSymbol { get; set; }
    public DateTimeOffset CheckedAt { get; set; } = DateTimeOffset.UtcNow;
}
