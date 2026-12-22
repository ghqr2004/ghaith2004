using CyberPortal.Domain.Entities.Ai;
using CyberPortal.Domain.Entities.Chat;
using CyberPortal.Domain.Entities.Governance;
using CyberPortal.Domain.Entities.PasswordStats;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberPortal.Infrastructure.Persistence.Configurations;

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> b)
    {
        b.ToTable("conversations");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.PairKey).HasColumnName("pair_key").HasMaxLength(100).IsRequired();
        b.Property(x => x.LastMessageAt).HasColumnName("last_message_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => x.PairKey).IsUnique().HasDatabaseName("ux_conversations_pair_key");
        b.HasIndex(x => x.LastMessageAt).HasDatabaseName("ix_conversations_last_msg");
    }
}

public sealed class ConversationParticipantConfiguration : IEntityTypeConfiguration<ConversationParticipant>
{
    public void Configure(EntityTypeBuilder<ConversationParticipant> b)
    {
        b.ToTable("conversation_participants");
        b.HasKey(x => new { x.ConversationId, x.UserId });
        b.Property(x => x.ConversationId).HasColumnName("conversation_id");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.JoinedAt).HasColumnName("joined_at").HasDefaultValueSql("now()");
        b.Property(x => x.LastReadAt).HasColumnName("last_read_at");

        b.HasOne(x => x.Conversation).WithMany(c => c.Participants).HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> b)
    {
        b.ToTable("messages");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.ConversationId).HasColumnName("conversation_id").IsRequired();
        b.Property(x => x.SenderId).HasColumnName("sender_id").IsRequired();
        b.Property(x => x.MessageType).HasColumnName("message_type").HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.Body).HasColumnName("body").HasMaxLength(4000).IsRequired();
        b.Property(x => x.IsDeleted).HasColumnName("is_deleted").HasDefaultValue(false);
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.ConversationId, x.CreatedAt }).HasDatabaseName("ix_messages_conv_created");
        b.HasOne(x => x.Conversation).WithMany(c => c.Messages).HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class OwnerContactRequestConfiguration : IEntityTypeConfiguration<OwnerContactRequest>
{
    public void Configure(EntityTypeBuilder<OwnerContactRequest> b)
    {
        b.ToTable("owner_contact_requests", t =>
            t.HasCheckConstraint("ck_owner_req_status", "status IN ('Pending', 'Approved', 'Rejected')"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.RequesterId).HasColumnName("requester_id").IsRequired();
        b.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(500).IsRequired();
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.ReviewedById).HasColumnName("reviewed_by_id");
        b.Property(x => x.ReviewedAt).HasColumnName("reviewed_at");
        b.Property(x => x.ConversationId).HasColumnName("conversation_id");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.RequesterId, x.Status }).HasDatabaseName("ix_owner_req_requester_status");
        b.HasIndex(x => new { x.Status, x.CreatedAt }).HasDatabaseName("ix_owner_req_status_created");
        b.HasOne(x => x.Requester).WithMany().HasForeignKey(x => x.RequesterId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.ReviewedBy).WithMany().HasForeignKey(x => x.ReviewedById).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(x => x.Conversation).WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class PasswordAuditStatConfiguration : IEntityTypeConfiguration<PasswordAuditStat>
{
    public void Configure(EntityTypeBuilder<PasswordAuditStat> b)
    {
        b.ToTable("password_audit_stats", t =>
        {
            t.HasCheckConstraint("ck_pwd_stats_length", "length >= 0 AND length <= 1024");
            t.HasCheckConstraint("ck_pwd_stats_entropy", "entropy_bits >= 0");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.Length).HasColumnName("length").IsRequired();
        b.Property(x => x.EntropyBits).HasColumnName("entropy_bits").IsRequired();
        b.Property(x => x.StrengthLevel).HasColumnName("strength_level").HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.HasUpper).HasColumnName("has_upper").IsRequired();
        b.Property(x => x.HasLower).HasColumnName("has_lower").IsRequired();
        b.Property(x => x.HasDigit).HasColumnName("has_digit").IsRequired();
        b.Property(x => x.HasSymbol).HasColumnName("has_symbol").IsRequired();
        b.Property(x => x.CheckedAt).HasColumnName("checked_at").HasDefaultValueSql("now()");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.UserId, x.CheckedAt }).HasDatabaseName("ix_pwd_stats_user_date");
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class AiKnowledgeEntryConfiguration : IEntityTypeConfiguration<AiKnowledgeEntry>
{
    public void Configure(EntityTypeBuilder<AiKnowledgeEntry> b)
    {
        b.ToTable("ai_knowledge_entries");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.IntentKey).HasColumnName("intent_key").HasMaxLength(80).IsRequired();
        b.Property(x => x.KeywordsEn).HasColumnName("keywords_en").HasMaxLength(600).IsRequired();
        b.Property(x => x.KeywordsAr).HasColumnName("keywords_ar").HasMaxLength(600).IsRequired();
        b.Property(x => x.AnswerEn).HasColumnName("answer_en").HasMaxLength(2000).IsRequired();
        b.Property(x => x.AnswerAr).HasColumnName("answer_ar").HasMaxLength(2000).IsRequired();
        b.Property(x => x.RelatedPage).HasColumnName("related_page").HasMaxLength(60);
        b.Property(x => x.Priority).HasColumnName("priority").HasDefaultValue(10);
        b.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => x.IntentKey).IsUnique().HasDatabaseName("ux_ai_knowledge_intent");
    }
}

public sealed class AiSessionConfiguration : IEntityTypeConfiguration<AiSession>
{
    public void Configure(EntityTypeBuilder<AiSession> b)
    {
        b.ToTable("ai_sessions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(150).HasDefaultValue("New Chat").IsRequired();
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.UserId, x.UpdatedAt }).HasDatabaseName("ix_ai_sessions_user_updated");
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class AiMessageConfiguration : IEntityTypeConfiguration<AiMessage>
{
    public void Configure(EntityTypeBuilder<AiMessage> b)
    {
        b.ToTable("ai_messages");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.SessionId).HasColumnName("session_id").IsRequired();
        b.Property(x => x.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.Content).HasColumnName("content").HasMaxLength(4000).IsRequired();
        b.Property(x => x.MatchedIntent).HasColumnName("matched_intent").HasMaxLength(80);
        b.Property(x => x.Lang).HasColumnName("lang").HasMaxLength(5).HasDefaultValue("en").IsRequired();
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.SessionId, x.CreatedAt }).HasDatabaseName("ix_ai_messages_session_created");
        b.HasOne(x => x.Session).WithMany(s => s.Messages).HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("audit_logs");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.ActorUserId).HasColumnName("actor_user_id");
        b.Property(x => x.Action).HasColumnName("action").HasMaxLength(100).IsRequired();
        b.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(80).IsRequired();
        b.Property(x => x.EntityId).HasColumnName("entity_id").HasMaxLength(120);
        b.Property(x => x.IpAddress).HasColumnName("ip_address").HasMaxLength(64);
        b.Property(x => x.MetadataJson).HasColumnName("metadata_json").HasColumnType("jsonb");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.Action, x.CreatedAt }).HasDatabaseName("ix_audit_logs_action_date");
        b.HasIndex(x => x.ActorUserId).HasDatabaseName("ix_audit_logs_actor");
        b.HasOne(x => x.ActorUser).WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> b)
    {
        b.ToTable("system_settings");
        b.HasKey(x => x.Key);
        b.Property(x => x.Key).HasColumnName("key").HasMaxLength(100);
        b.Property(x => x.ValueJson).HasColumnName("value_json").HasColumnType("jsonb").IsRequired();
        b.Property(x => x.UpdatedById).HasColumnName("updated_by_id");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasOne(x => x.UpdatedBy).WithMany().HasForeignKey(x => x.UpdatedById).OnDelete(DeleteBehavior.SetNull);
    }
}
