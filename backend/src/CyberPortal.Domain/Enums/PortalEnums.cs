namespace CyberPortal.Domain.Enums;

public enum OtpPurpose
{
    VerifyEmail = 1,
    ResetPassword = 2,
    Login2Fa = 3
}

public enum ScamSeverity
{
    Low = 1,
    Medium = 2,
    High = 3
}

public enum MessageType
{
    Text = 1,
    ChecklistScoreShare = 2,
    SystemNotice = 3
}

public enum AiMessageRole
{
    User = 1,
    Assistant = 2
}

public enum PasswordStrengthLevel
{
    VeryWeak = 1,
    Fair = 2,
    Strong = 3,
    Excellent = 4
}

public enum ContactRequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}
