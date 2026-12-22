using CyberPortal.Domain.Entities.Checklists;
using CyberPortal.Domain.Entities.Scams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberPortal.Infrastructure.Persistence.Configurations;

public sealed class ChecklistCategoryConfiguration : IEntityTypeConfiguration<ChecklistCategory>
{
    public void Configure(EntityTypeBuilder<ChecklistCategory> b)
    {
        b.ToTable("checklist_categories");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.Slug).HasColumnName("slug").HasMaxLength(60).IsRequired();
        b.Property(x => x.TitleEn).HasColumnName("title_en").HasMaxLength(200).IsRequired();
        b.Property(x => x.TitleAr).HasColumnName("title_ar").HasMaxLength(200).IsRequired();
        b.Property(x => x.TabLabelEn).HasColumnName("tab_label_en").HasMaxLength(120).IsRequired();
        b.Property(x => x.TabLabelAr).HasColumnName("tab_label_ar").HasMaxLength(120).IsRequired();
        b.Property(x => x.PageNumber).HasColumnName("page_number").IsRequired();
        b.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("ux_checklist_categories_slug");
    }
}

public sealed class ChecklistItemConfiguration : IEntityTypeConfiguration<ChecklistItem>
{
    public void Configure(EntityTypeBuilder<ChecklistItem> b)
    {
        b.ToTable("checklist_items", t =>
            t.HasCheckConstraint("ck_checklist_items_weight", "severity_weight BETWEEN 1 AND 3"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.CategoryId).HasColumnName("category_id").IsRequired();
        b.Property(x => x.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
        b.Property(x => x.TitleEn).HasColumnName("title_en").HasMaxLength(250).IsRequired();
        b.Property(x => x.TitleAr).HasColumnName("title_ar").HasMaxLength(250).IsRequired();
        b.Property(x => x.DescEn).HasColumnName("desc_en").HasMaxLength(600).IsRequired();
        b.Property(x => x.DescAr).HasColumnName("desc_ar").HasMaxLength(600).IsRequired();
        b.Property(x => x.SeverityWeight).HasColumnName("severity_weight").HasDefaultValue(1);
        b.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        b.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => x.Code).IsUnique().HasDatabaseName("ux_checklist_items_code");
        b.HasIndex(x => new { x.CategoryId, x.SortOrder }).HasDatabaseName("ix_checklist_items_category_sort");

        b.HasOne(x => x.Category).WithMany(c => c.Items).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class UserChecklistProgressConfiguration : IEntityTypeConfiguration<UserChecklistProgress>
{
    public void Configure(EntityTypeBuilder<UserChecklistProgress> b)
    {
        b.ToTable("user_checklist_progress");
        b.HasKey(x => new { x.UserId, x.ItemId });
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.ItemId).HasColumnName("item_id");
        b.Property(x => x.IsCompleted).HasColumnName("is_completed").HasDefaultValue(false);
        b.Property(x => x.CompletedAt).HasColumnName("completed_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Item).WithMany(i => i.UserProgress).HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ScamCategoryConfiguration : IEntityTypeConfiguration<ScamCategory>
{
    public void Configure(EntityTypeBuilder<ScamCategory> b)
    {
        b.ToTable("scam_categories");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.Slug).HasColumnName("slug").HasMaxLength(60).IsRequired();
        b.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(120).IsRequired();
        b.Property(x => x.NameAr).HasColumnName("name_ar").HasMaxLength(120).IsRequired();
        b.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("ux_scam_categories_slug");
    }
}

public sealed class ScamArticleConfiguration : IEntityTypeConfiguration<ScamArticle>
{
    public void Configure(EntityTypeBuilder<ScamArticle> b)
    {
        b.ToTable("scam_articles");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.CategoryId).HasColumnName("category_id").IsRequired();
        b.Property(x => x.TagEn).HasColumnName("tag_en").HasMaxLength(80).IsRequired();
        b.Property(x => x.TagAr).HasColumnName("tag_ar").HasMaxLength(80).IsRequired();
        b.Property(x => x.TitleEn).HasColumnName("title_en").HasMaxLength(250).IsRequired();
        b.Property(x => x.TitleAr).HasColumnName("title_ar").HasMaxLength(250).IsRequired();
        b.Property(x => x.DescEn).HasColumnName("desc_en").HasMaxLength(1200).IsRequired();
        b.Property(x => x.DescAr).HasColumnName("desc_ar").HasMaxLength(1200).IsRequired();
        b.Property(x => x.TipEn).HasColumnName("tip_en").HasMaxLength(1000).IsRequired();
        b.Property(x => x.TipAr).HasColumnName("tip_ar").HasMaxLength(1000).IsRequired();
        b.Property(x => x.Severity).HasColumnName("severity").HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.IsPublished).HasColumnName("is_published").HasDefaultValue(true);
        b.Property(x => x.CreatedById).HasColumnName("created_by_id");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.CategoryId, x.IsPublished }).HasDatabaseName("ix_scam_articles_cat_pub");
        b.HasOne(x => x.Category).WithMany(c => c.Articles).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.SetNull);
    }
}
