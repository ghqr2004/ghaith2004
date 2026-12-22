using CyberPortal.Domain.Entities.Quizzes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberPortal.Infrastructure.Persistence.Configurations;

public sealed class QuizConfiguration : IEntityTypeConfiguration<Quiz>
{
    public void Configure(EntityTypeBuilder<Quiz> b)
    {
        b.ToTable("quizzes", t =>
            t.HasCheckConstraint("ck_quizzes_passing_pct", "passing_score_percent BETWEEN 0 AND 100"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.Slug).HasColumnName("slug").HasMaxLength(80).IsRequired();
        b.Property(x => x.TitleEn).HasColumnName("title_en").HasMaxLength(200).IsRequired();
        b.Property(x => x.TitleAr).HasColumnName("title_ar").HasMaxLength(200).IsRequired();
        b.Property(x => x.DescEn).HasColumnName("desc_en").HasMaxLength(600).IsRequired();
        b.Property(x => x.DescAr).HasColumnName("desc_ar").HasMaxLength(600).IsRequired();
        b.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        b.Property(x => x.PassingScorePercent).HasColumnName("passing_score_percent").HasDefaultValue(60);
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("ux_quizzes_slug");
    }
}

public sealed class QuizQuestionConfiguration : IEntityTypeConfiguration<QuizQuestion>
{
    public void Configure(EntityTypeBuilder<QuizQuestion> b)
    {
        b.ToTable("quiz_questions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.QuizId).HasColumnName("quiz_id").IsRequired();
        b.Property(x => x.QuestionEn).HasColumnName("question_en").HasMaxLength(600).IsRequired();
        b.Property(x => x.QuestionAr).HasColumnName("question_ar").HasMaxLength(600).IsRequired();
        b.Property(x => x.ExplanationEn).HasColumnName("explanation_en").HasMaxLength(600).IsRequired();
        b.Property(x => x.ExplanationAr).HasColumnName("explanation_ar").HasMaxLength(600).IsRequired();
        b.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.QuizId, x.SortOrder }).HasDatabaseName("ix_quiz_questions_quiz_sort");
        b.HasOne(x => x.Quiz).WithMany(q => q.Questions).HasForeignKey(x => x.QuizId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class QuizOptionConfiguration : IEntityTypeConfiguration<QuizOption>
{
    public void Configure(EntityTypeBuilder<QuizOption> b)
    {
        b.ToTable("quiz_options");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.QuestionId).HasColumnName("question_id").IsRequired();
        b.Property(x => x.OptionEn).HasColumnName("option_en").HasMaxLength(400).IsRequired();
        b.Property(x => x.OptionAr).HasColumnName("option_ar").HasMaxLength(400).IsRequired();
        b.Property(x => x.IsCorrect).HasColumnName("is_correct").HasDefaultValue(false);
        b.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.QuestionId, x.SortOrder }).HasDatabaseName("ix_quiz_options_question_sort");
        b.HasOne(x => x.Question).WithMany(q => q.Options).HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class QuizAttemptConfiguration : IEntityTypeConfiguration<QuizAttempt>
{
    public void Configure(EntityTypeBuilder<QuizAttempt> b)
    {
        b.ToTable("quiz_attempts");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.QuizId).HasColumnName("quiz_id").IsRequired();
        b.Property(x => x.Score).HasColumnName("score").IsRequired();
        b.Property(x => x.TotalQuestions).HasColumnName("total_questions").IsRequired();
        b.Property(x => x.Percentage).HasColumnName("percentage").HasPrecision(5, 2).IsRequired();
        b.Property(x => x.LangUsed).HasColumnName("lang_used").HasMaxLength(5).HasDefaultValue("en").IsRequired();
        b.Property(x => x.SubmittedAt).HasColumnName("submitted_at").HasDefaultValueSql("now()");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.UserId, x.SubmittedAt }).HasDatabaseName("ix_quiz_attempts_user_date");
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Quiz).WithMany(q => q.Attempts).HasForeignKey(x => x.QuizId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class QuizAttemptAnswerConfiguration : IEntityTypeConfiguration<QuizAttemptAnswer>
{
    public void Configure(EntityTypeBuilder<QuizAttemptAnswer> b)
    {
        b.ToTable("quiz_attempt_answers");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").HasDefaultValueSql("gen_random_uuid()");
        b.Property(x => x.AttemptId).HasColumnName("attempt_id").IsRequired();
        b.Property(x => x.QuestionId).HasColumnName("question_id").IsRequired();
        b.Property(x => x.SelectedOptionId).HasColumnName("selected_option_id").IsRequired();
        b.Property(x => x.IsCorrect).HasColumnName("is_correct").IsRequired();
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.AttemptId, x.QuestionId }).IsUnique().HasDatabaseName("ux_attempt_answers_attempt_question");
        b.HasOne(x => x.Attempt).WithMany(a => a.Answers).HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.SelectedOption).WithMany().HasForeignKey(x => x.SelectedOptionId).OnDelete(DeleteBehavior.Restrict);
    }
}
