using CyberPortal.Domain.Common;
using CyberPortal.Domain.Entities.Identity;

namespace CyberPortal.Domain.Entities.Quizzes;

public sealed class Quiz : BaseEntity
{
    public string Slug { get; set; } = string.Empty;
    public string TitleEn { get; set; } = string.Empty;
    public string TitleAr { get; set; } = string.Empty;
    public string DescEn { get; set; } = string.Empty;
    public string DescAr { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int PassingScorePercent { get; set; } = 60;

    public ICollection<QuizQuestion> Questions { get; set; } = new List<QuizQuestion>();
    public ICollection<QuizAttempt> Attempts { get; set; } = new List<QuizAttempt>();
}

public sealed class QuizQuestion : BaseEntity
{
    public Guid QuizId { get; set; }
    public Quiz Quiz { get; set; } = null!;

    public string QuestionEn { get; set; } = string.Empty;
    public string QuestionAr { get; set; } = string.Empty;
    public string ExplanationEn { get; set; } = string.Empty;
    public string ExplanationAr { get; set; } = string.Empty;
    public int SortOrder { get; set; }

    public ICollection<QuizOption> Options { get; set; } = new List<QuizOption>();
}

public sealed class QuizOption : BaseEntity
{
    public Guid QuestionId { get; set; }
    public QuizQuestion Question { get; set; } = null!;

    public string OptionEn { get; set; } = string.Empty;
    public string OptionAr { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int SortOrder { get; set; }
}

public sealed class QuizAttempt : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid QuizId { get; set; }
    public Quiz Quiz { get; set; } = null!;

    public int Score { get; set; }
    public int TotalQuestions { get; set; }
    public decimal Percentage { get; set; }
    public string LangUsed { get; set; } = "en";
    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<QuizAttemptAnswer> Answers { get; set; } = new List<QuizAttemptAnswer>();
}

public sealed class QuizAttemptAnswer : BaseEntity
{
    public Guid AttemptId { get; set; }
    public QuizAttempt Attempt { get; set; } = null!;

    public Guid QuestionId { get; set; }
    public QuizQuestion Question { get; set; } = null!;

    public Guid SelectedOptionId { get; set; }
    public QuizOption SelectedOption { get; set; } = null!;

    public bool IsCorrect { get; set; }
}
