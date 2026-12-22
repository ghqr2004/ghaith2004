using CyberPortal.Application.Common;
using CyberPortal.Domain.Enums;

namespace CyberPortal.Application.Core;

// ---------------- USERS ----------------
public sealed record UserProfileDto(
    Guid Id,
    string FullName,
    string Username,
    string Email,
    string? Major,
    string PreferredLang,
    bool IsEmailVerified,
    IReadOnlyCollection<string> Roles,
    int ChecklistPercent,
    int? BestQuizPercentage,
    int PasswordChecksCount,
    DateTimeOffset CreatedAt);

public sealed record UpdateProfileRequest(
    string FullName,
    string? Major,
    string PreferredLang);

public sealed record UserLookupDto(
    Guid Id,
    string Username,
    string FullName);

// ---------------- CHECKLISTS ----------------
public sealed record ChecklistItemDto(
    Guid Id,
    string Code,
    string TitleEn,
    string TitleAr,
    string DescEn,
    string DescAr,
    int SeverityWeight,
    int SortOrder,
    bool IsCompleted,
    DateTimeOffset? CompletedAt);

public sealed record ChecklistCategoryDto(
    Guid Id,
    string Slug,
    string TitleEn,
    string TitleAr,
    string TabLabelEn,
    string TabLabelAr,
    int PageNumber,
    int SortOrder,
    IReadOnlyList<ChecklistItemDto> Items);

public sealed record CategoryProgressDto(
    Guid CategoryId,
    string Slug,
    int PageNumber,
    int CompletedCount,
    int TotalCount,
    int Percent);

public sealed record ChecklistProgressDto(
    int CompletedCount,
    int TotalCount,
    int Percent,
    int WeightedScorePercent,
    IReadOnlyList<CategoryProgressDto> Categories);

public sealed record ToggleChecklistRequest(bool? IsCompleted = null);

public sealed record CreateChecklistItemRequest(
    Guid CategoryId,
    string Code,
    string TitleEn,
    string TitleAr,
    string DescEn,
    string DescAr,
    int SeverityWeight = 1,
    int SortOrder = 0);

public sealed record UpdateChecklistItemRequest(
    string TitleEn,
    string TitleAr,
    string DescEn,
    string DescAr,
    int SeverityWeight = 1,
    int SortOrder = 0,
    bool IsActive = true);

// ---------------- SCAMS & FAQ CMS ----------------
public sealed record ScamCategoryDto(
    Guid Id,
    string Slug,
    string NameEn,
    string NameAr,
    int SortOrder,
    int PublishedCount);

public sealed record ScamArticleDto(
    Guid Id,
    Guid CategoryId,
    string CategorySlug,
    string TagEn,
    string TagAr,
    string TitleEn,
    string TitleAr,
    string DescEn,
    string DescAr,
    string TipEn,
    string TipAr,
    ScamSeverity Severity,
    bool IsPublished,
    DateTimeOffset UpdatedAt);

public sealed record ScamQuery(
    string? Category = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20,
    bool IncludeUnpublished = false);

public sealed record SaveScamArticleRequest(
    Guid CategoryId,
    string TagEn,
    string TagAr,
    string TitleEn,
    string TitleAr,
    string DescEn,
    string DescAr,
    string TipEn,
    string TipAr,
    ScamSeverity Severity = ScamSeverity.Medium,
    bool IsPublished = true);

// ---------------- QUIZZES ----------------
public sealed record QuizSummaryDto(
    Guid Id,
    string Slug,
    string TitleEn,
    string TitleAr,
    string DescEn,
    string DescAr,
    int PassingScorePercent,
    int QuestionCount);

public sealed record QuizOptionPublicDto(
    Guid Id,
    string OptionEn,
    string OptionAr,
    int SortOrder);

public sealed record QuizQuestionPublicDto(
    Guid Id,
    string QuestionEn,
    string QuestionAr,
    int SortOrder,
    IReadOnlyList<QuizOptionPublicDto> Options);

public sealed record QuizDetailDto(
    Guid Id,
    string Slug,
    string TitleEn,
    string TitleAr,
    string DescEn,
    string DescAr,
    int PassingScorePercent,
    IReadOnlyList<QuizQuestionPublicDto> Questions);

public sealed record QuizAnswerSubmission(
    Guid QuestionId,
    Guid SelectedOptionId);

public sealed record SubmitQuizRequest(
    string LangUsed,
    IReadOnlyList<QuizAnswerSubmission> Answers);

public sealed record GradedQuestionResultDto(
    Guid QuestionId,
    Guid? SelectedOptionId,
    Guid CorrectOptionId,
    bool IsCorrect,
    string ExplanationEn,
    string ExplanationAr);

public sealed record SubmitQuizResponse(
    Guid? AttemptId,
    int Score,
    int TotalQuestions,
    decimal Percentage,
    bool Passed,
    IReadOnlyList<GradedQuestionResultDto> Results);

public sealed record QuizAttemptSummaryDto(
    Guid Id,
    string QuizSlug,
    string QuizTitleEn,
    string QuizTitleAr,
    int Score,
    int TotalQuestions,
    decimal Percentage,
    string LangUsed,
    DateTimeOffset SubmittedAt);

public sealed record QuizAttemptDetailDto(
    QuizAttemptSummaryDto Summary,
    IReadOnlyList<GradedQuestionResultDto> Answers);

public sealed record SaveQuizOptionRequest(
    string OptionEn,
    string OptionAr,
    bool IsCorrect,
    int SortOrder);

public sealed record SaveQuizQuestionRequest(
    string QuestionEn,
    string QuestionAr,
    string ExplanationEn,
    string ExplanationAr,
    int SortOrder,
    IReadOnlyList<SaveQuizOptionRequest> Options);

// ---------------- PASSWORD STATS (ZERO-KNOWLEDGE) ----------------
public sealed record RecordPasswordStatRequest(
    int Length,
    int EntropyBits,
    PasswordStrengthLevel StrengthLevel,
    bool HasUpper,
    bool HasLower,
    bool HasDigit,
    bool HasSymbol);

public sealed record PasswordStatSummaryDto(
    int TotalChecks,
    double AverageEntropyBits,
    int MaxEntropyBits,
    PasswordStrengthLevel? LatestStrength,
    IReadOnlyList<PasswordStatPointDto> RecentChecks);

public sealed record PasswordStatPointDto(
    int Length,
    int EntropyBits,
    PasswordStrengthLevel StrengthLevel,
    DateTimeOffset CheckedAt);
