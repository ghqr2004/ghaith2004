namespace CyberPortal.Domain.Constants;

public static class RoleNames
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Moderator = "Moderator";
    public const string Student = "Student";

    public static readonly string[] All = [SuperAdmin, Moderator, Student];
}

public static class PermissionCodes
{
    public const string UsersRead = "users.read";
    public const string UsersManage = "users.manage";
    public const string RolesManage = "roles.manage";

    public const string ChecklistsWrite = "checklists.write";
    public const string ScamsWrite = "scams.write";
    public const string QuizzesWrite = "quizzes.write";
    public const string AiKnowledgeWrite = "ai.knowledge.write";

    public const string ConversationsMonitor = "conversations.monitor";
    public const string ConversationsReplyAsAdmin = "conversations.reply_as_admin";

    public const string AuditRead = "audit.read";
    public const string DashboardStatsRead = "dashboard.stats.read";
    public const string DbExport = "db.export";

    public static readonly (string Code, string Module, string Description)[] All =
    [
        (UsersRead, "Users", "View registered users directory"),
        (UsersManage, "Users", "Activate or deactivate user accounts"),
        (RolesManage, "RBAC", "Assign or revoke roles on user accounts"),
        (ChecklistsWrite, "Checklists", "Create, update, or disable checklist items"),
        (ScamsWrite, "Scams", "Create, update, or delete phishing guides and FAQs"),
        (QuizzesWrite, "Quizzes", "Create, update, or delete quiz questions and options"),
        (AiKnowledgeWrite, "AI", "Manage AI assistant knowledge base entries"),
        (ConversationsMonitor, "Chat", "View all site conversations for moderation (audited)"),
        (ConversationsReplyAsAdmin, "Chat", "Reply inside conversations as site owner"),
        (AuditRead, "Governance", "View security audit logs"),
        (DashboardStatsRead, "Governance", "View aggregated portal analytics"),
        (DbExport, "Governance", "Export safe database snapshots in JSON")
    ];
}
