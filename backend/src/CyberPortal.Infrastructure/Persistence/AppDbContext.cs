using CyberPortal.Domain.Common;
using CyberPortal.Domain.Entities.Ai;
using CyberPortal.Domain.Entities.Chat;
using CyberPortal.Domain.Entities.Checklists;
using CyberPortal.Domain.Entities.Governance;
using CyberPortal.Domain.Entities.Identity;
using CyberPortal.Domain.Entities.PasswordStats;
using CyberPortal.Domain.Entities.Quizzes;
using CyberPortal.Domain.Entities.Scams;
using Microsoft.EntityFrameworkCore;

namespace CyberPortal.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Identity & RBAC (7)
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();

    // Checklists (3)
    public DbSet<ChecklistCategory> ChecklistCategories => Set<ChecklistCategory>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<UserChecklistProgress> UserChecklistProgress => Set<UserChecklistProgress>();

    // Scams & FAQ CMS (2)
    public DbSet<ScamCategory> ScamCategories => Set<ScamCategory>();
    public DbSet<ScamArticle> ScamArticles => Set<ScamArticle>();

    // Quizzes (5)
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<QuizQuestion> QuizQuestions => Set<QuizQuestion>();
    public DbSet<QuizOption> QuizOptions => Set<QuizOption>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<QuizAttemptAnswer> QuizAttemptAnswers => Set<QuizAttemptAnswer>();

    // Direct Chat (4)
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationParticipant> ConversationParticipants => Set<ConversationParticipant>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<OwnerContactRequest> OwnerContactRequests => Set<OwnerContactRequest>();

    // Password Analyzer Zero-Knowledge Stats (1)
    public DbSet<PasswordAuditStat> PasswordAuditStats => Set<PasswordAuditStat>();

    // Cyber AI Assistant (3)
    public DbSet<AiKnowledgeEntry> AiKnowledgeEntries => Set<AiKnowledgeEntry>();
    public DbSet<AiSession> AiSessions => Set<AiSession>();
    public DbSet<AiMessage> AiMessages => Set<AiMessage>();

    // Governance & Audit (2)
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        UpdateAuditTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        UpdateAuditTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void UpdateAuditTimestamps()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
    }
}
