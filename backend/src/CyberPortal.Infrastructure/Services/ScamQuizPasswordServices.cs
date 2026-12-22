using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Application.Core;
using CyberPortal.Domain.Entities.PasswordStats;
using CyberPortal.Domain.Entities.Quizzes;
using CyberPortal.Domain.Entities.Scams;
using CyberPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberPortal.Infrastructure.Services;

public sealed class ScamService(
    AppDbContext db,
    IAuditLogger auditLogger) : IScamService
{
    public async Task<IReadOnlyList<ScamCategoryDto>> GetCategoriesAsync(CancellationToken ct = default)
    {
        return await db.ScamCategories
            .AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .Select(c => new ScamCategoryDto(
                c.Id, c.Slug, c.NameEn, c.NameAr, c.SortOrder,
                c.Articles.Count(a => a.IsPublished)))
            .ToListAsync(ct);
    }

    public async Task<PagedResult<ScamArticleDto>> GetArticlesAsync(ScamQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        var q = db.ScamArticles
            .AsNoTracking()
            .Include(a => a.Category)
            .AsQueryable();

        if (!query.IncludeUnpublished)
            q = q.Where(a => a.IsPublished);

        if (!string.IsNullOrWhiteSpace(query.Category) &&
            !string.Equals(query.Category, "all", StringComparison.OrdinalIgnoreCase))
        {
            var catSlug = query.Category.Trim().ToLowerInvariant();
            q = q.Where(a => a.Category.Slug == catSlug);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            q = q.Where(a =>
                EF.Functions.ILike(a.TitleEn, pattern) ||
                EF.Functions.ILike(a.TitleAr, pattern) ||
                EF.Functions.ILike(a.DescEn, pattern) ||
                EF.Functions.ILike(a.DescAr, pattern) ||
                EF.Functions.ILike(a.TipEn, pattern) ||
                EF.Functions.ILike(a.TipAr, pattern) ||
                EF.Functions.ILike(a.TagEn, pattern) ||
                EF.Functions.ILike(a.TagAr, pattern));
        }

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderBy(a => a.Category.SortOrder)
            .ThenByDescending(a => a.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => MapDto(a))
            .ToListAsync(ct);

        return new PagedResult<ScamArticleDto>(items, page, pageSize, total);
    }

    public async Task<ScamArticleDto> GetArticleByIdAsync(Guid id, bool includeUnpublished, CancellationToken ct = default)
    {
        var article = await db.ScamArticles
            .AsNoTracking()
            .Include(a => a.Category)
            .FirstOrDefaultAsync(a => a.Id == id && (includeUnpublished || a.IsPublished), ct)
            ?? throw new NotFoundAppException("Guide not found.", "الدليل غير موجود.");

        return MapDto(article);
    }

    public async Task<ScamArticleDto> CreateArticleAsync(SaveScamArticleRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var category = await db.ScamCategories.FirstOrDefaultAsync(c => c.Id == request.CategoryId, ct)
            ?? throw new NotFoundAppException("Scam category not found.", "الفئة غير موجودة.");

        var article = new ScamArticle
        {
            CategoryId = category.Id,
            TagEn = request.TagEn.Trim(),
            TagAr = request.TagAr.Trim(),
            TitleEn = request.TitleEn.Trim(),
            TitleAr = request.TitleAr.Trim(),
            DescEn = request.DescEn.Trim(),
            DescAr = request.DescAr.Trim(),
            TipEn = request.TipEn.Trim(),
            TipAr = request.TipAr.Trim(),
            Severity = request.Severity,
            IsPublished = request.IsPublished,
            CreatedById = actorUserId
        };
        db.ScamArticles.Add(article);
        await db.SaveChangesAsync(ct);

        article.Category = category;
        await auditLogger.LogAsync("SCAM_CREATED", "ScamArticle", article.Id.ToString(), actorUserId, new { article.TitleEn }, ct);
        return MapDto(article);
    }

    public async Task<ScamArticleDto> UpdateArticleAsync(Guid id, SaveScamArticleRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var article = await db.ScamArticles.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundAppException("Guide not found.", "الدليل غير موجود.");

        var category = await db.ScamCategories.FirstOrDefaultAsync(c => c.Id == request.CategoryId, ct)
            ?? throw new NotFoundAppException("Scam category not found.", "الفئة غير موجودة.");

        article.CategoryId = category.Id;
        article.TagEn = request.TagEn.Trim();
        article.TagAr = request.TagAr.Trim();
        article.TitleEn = request.TitleEn.Trim();
        article.TitleAr = request.TitleAr.Trim();
        article.DescEn = request.DescEn.Trim();
        article.DescAr = request.DescAr.Trim();
        article.TipEn = request.TipEn.Trim();
        article.TipAr = request.TipAr.Trim();
        article.Severity = request.Severity;
        article.IsPublished = request.IsPublished;
        await db.SaveChangesAsync(ct);

        article.Category = category;
        await auditLogger.LogAsync("SCAM_UPDATED", "ScamArticle", article.Id.ToString(), actorUserId, new { article.TitleEn, article.IsPublished }, ct);
        return MapDto(article);
    }

    public async Task DeleteArticleAsync(Guid id, Guid actorUserId, CancellationToken ct = default)
    {
        var article = await db.ScamArticles.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundAppException("Guide not found.", "الدليل غير موجود.");

        db.ScamArticles.Remove(article);
        await db.SaveChangesAsync(ct);
        await auditLogger.LogAsync("SCAM_DELETED", "ScamArticle", id.ToString(), actorUserId, new { article.TitleEn }, ct);
    }

    private static ScamArticleDto MapDto(ScamArticle a) =>
        new(a.Id, a.CategoryId, a.Category.Slug, a.TagEn, a.TagAr, a.TitleEn, a.TitleAr,
            a.DescEn, a.DescAr, a.TipEn, a.TipAr, a.Severity, a.IsPublished, a.UpdatedAt);
}

public sealed class QuizService(
    AppDbContext db,
    IAuditLogger auditLogger) : IQuizService
{
    public async Task<IReadOnlyList<QuizSummaryDto>> GetQuizzesAsync(CancellationToken ct = default)
    {
        return await db.Quizzes
            .AsNoTracking()
            .Where(q => q.IsActive)
            .OrderBy(q => q.CreatedAt)
            .Select(q => new QuizSummaryDto(
                q.Id, q.Slug, q.TitleEn, q.TitleAr, q.DescEn, q.DescAr,
                q.PassingScorePercent, q.Questions.Count))
            .ToListAsync(ct);
    }

    public async Task<QuizDetailDto> GetQuizBySlugAsync(string slug, CancellationToken ct = default)
    {
        var quiz = await db.Quizzes
            .AsNoTracking()
            .Where(q => q.Slug == slug && q.IsActive)
            .Include(q => q.Questions.OrderBy(qq => qq.SortOrder))
                .ThenInclude(qq => qq.Options.OrderBy(o => o.SortOrder))
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundAppException("Quiz not found.", "الاختبار غير موجود.");

        // Security: never expose isCorrect or explanations before submission!
        return new QuizDetailDto(
            quiz.Id, quiz.Slug, quiz.TitleEn, quiz.TitleAr, quiz.DescEn, quiz.DescAr,
            quiz.PassingScorePercent,
            quiz.Questions.Select(qq => new QuizQuestionPublicDto(
                qq.Id, qq.QuestionEn, qq.QuestionAr, qq.SortOrder,
                qq.Options.Select(o => new QuizOptionPublicDto(o.Id, o.OptionEn, o.OptionAr, o.SortOrder)).ToList()
            )).ToList());
    }

    public async Task<SubmitQuizResponse> SubmitQuizAsync(
        string slug,
        SubmitQuizRequest request,
        Guid? userId,
        CancellationToken ct = default)
    {
        var quiz = await db.Quizzes
            .Include(q => q.Questions.OrderBy(qq => qq.SortOrder))
                .ThenInclude(qq => qq.Options)
            .FirstOrDefaultAsync(q => q.Slug == slug && q.IsActive, ct)
            ?? throw new NotFoundAppException("Quiz not found.", "الاختبار غير موجود.");

        var submittedMap = request.Answers
            .GroupBy(a => a.QuestionId)
            .ToDictionary(g => g.Key, g => g.First().SelectedOptionId);

        int score = 0;
        var results = new List<GradedQuestionResultDto>();
        var answerEntities = new List<QuizAttemptAnswer>();

        foreach (var q in quiz.Questions)
        {
            var correctOpt = q.Options.FirstOrDefault(o => o.IsCorrect);
            Guid? selectedId = submittedMap.TryGetValue(q.Id, out var sid) ? sid : null;
            var matchedSelected = selectedId.HasValue ? q.Options.FirstOrDefault(o => o.Id == selectedId.Value) : null;
            var isCorrect = matchedSelected is not null && matchedSelected.IsCorrect;
            if (isCorrect) score++;

            results.Add(new GradedQuestionResultDto(
                q.Id, matchedSelected?.Id, correctOpt?.Id ?? Guid.Empty,
                isCorrect, q.ExplanationEn, q.ExplanationAr));

            if (userId.HasValue && matchedSelected is not null)
            {
                answerEntities.Add(new QuizAttemptAnswer
                {
                    QuestionId = q.Id,
                    SelectedOptionId = matchedSelected.Id,
                    IsCorrect = isCorrect
                });
            }
        }

        var total = quiz.Questions.Count;
        var pct = total == 0 ? 0m : Math.Round(score * 100m / total, 2);
        Guid? attemptId = null;

        if (userId.HasValue)
        {
            var attempt = new QuizAttempt
            {
                UserId = userId.Value,
                QuizId = quiz.Id,
                Score = score,
                TotalQuestions = total,
                Percentage = pct,
                LangUsed = request.LangUsed == "ar" ? "ar" : "en",
                SubmittedAt = DateTimeOffset.UtcNow,
                Answers = answerEntities
            };
            db.QuizAttempts.Add(attempt);
            await db.SaveChangesAsync(ct);
            attemptId = attempt.Id;
        }

        return new SubmitQuizResponse(
            attemptId, score, total, pct, pct >= quiz.PassingScorePercent, results);
    }

    public async Task<IReadOnlyList<QuizAttemptSummaryDto>> GetMyAttemptsAsync(Guid userId, CancellationToken ct = default)
    {
        return await db.QuizAttempts
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .Include(a => a.Quiz)
            .OrderByDescending(a => a.SubmittedAt)
            .Take(50)
            .Select(a => new QuizAttemptSummaryDto(
                a.Id, a.Quiz.Slug, a.Quiz.TitleEn, a.Quiz.TitleAr,
                a.Score, a.TotalQuestions, a.Percentage, a.LangUsed, a.SubmittedAt))
            .ToListAsync(ct);
    }

    public async Task<QuizAttemptDetailDto> GetMyAttemptDetailAsync(Guid userId, Guid attemptId, CancellationToken ct = default)
    {
        var attempt = await db.QuizAttempts
            .AsNoTracking()
            .Include(a => a.Quiz)
                .ThenInclude(q => q.Questions)
                    .ThenInclude(qq => qq.Options)
            .Include(a => a.Answers)
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.UserId == userId, ct)
            ?? throw new NotFoundAppException("Attempt not found.", "المحاولة غير موجودة.");

        var answerMap = attempt.Answers.ToDictionary(a => a.QuestionId);
        var details = attempt.Quiz.Questions.OrderBy(q => q.SortOrder).Select(q =>
        {
            answerMap.TryGetValue(q.Id, out var ans);
            var correctOpt = q.Options.FirstOrDefault(o => o.IsCorrect);
            return new GradedQuestionResultDto(
                q.Id, ans?.SelectedOptionId, correctOpt?.Id ?? Guid.Empty,
                ans?.IsCorrect ?? false, q.ExplanationEn, q.ExplanationAr);
        }).ToList();

        return new QuizAttemptDetailDto(
            new QuizAttemptSummaryDto(
                attempt.Id, attempt.Quiz.Slug, attempt.Quiz.TitleEn, attempt.Quiz.TitleAr,
                attempt.Score, attempt.TotalQuestions, attempt.Percentage, attempt.LangUsed, attempt.SubmittedAt),
            details);
    }

    public async Task<QuizQuestionPublicDto> AddQuestionAsync(string slug, SaveQuizQuestionRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var quiz = await db.Quizzes.FirstOrDefaultAsync(q => q.Slug == slug, ct)
            ?? throw new NotFoundAppException("Quiz not found.", "الاختبار غير موجود.");

        var question = new QuizQuestion
        {
            QuizId = quiz.Id,
            QuestionEn = request.QuestionEn.Trim(),
            QuestionAr = request.QuestionAr.Trim(),
            ExplanationEn = request.ExplanationEn.Trim(),
            ExplanationAr = request.ExplanationAr.Trim(),
            SortOrder = request.SortOrder,
            Options = request.Options.Select(o => new QuizOption
            {
                OptionEn = o.OptionEn.Trim(),
                OptionAr = o.OptionAr.Trim(),
                IsCorrect = o.IsCorrect,
                SortOrder = o.SortOrder
            }).ToList()
        };
        db.QuizQuestions.Add(question);
        await db.SaveChangesAsync(ct);

        await auditLogger.LogAsync("QUIZ_QUESTION_CREATED", "QuizQuestion", question.Id.ToString(), actorUserId, new { slug }, ct);
        return new QuizQuestionPublicDto(
            question.Id, question.QuestionEn, question.QuestionAr, question.SortOrder,
            question.Options.OrderBy(o => o.SortOrder).Select(o => new QuizOptionPublicDto(o.Id, o.OptionEn, o.OptionAr, o.SortOrder)).ToList());
    }

    public async Task<QuizQuestionPublicDto> UpdateQuestionAsync(Guid questionId, SaveQuizQuestionRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var question = await db.QuizQuestions
            .Include(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == questionId, ct)
            ?? throw new NotFoundAppException("Question not found.", "السؤال غير موجود.");

        question.QuestionEn = request.QuestionEn.Trim();
        question.QuestionAr = request.QuestionAr.Trim();
        question.ExplanationEn = request.ExplanationEn.Trim();
        question.ExplanationAr = request.ExplanationAr.Trim();
        question.SortOrder = request.SortOrder;

        db.QuizOptions.RemoveRange(question.Options);
        question.Options = request.Options.Select(o => new QuizOption
        {
            QuestionId = question.Id,
            OptionEn = o.OptionEn.Trim(),
            OptionAr = o.OptionAr.Trim(),
            IsCorrect = o.IsCorrect,
            SortOrder = o.SortOrder
        }).ToList();

        await db.SaveChangesAsync(ct);
        await auditLogger.LogAsync("QUIZ_QUESTION_UPDATED", "QuizQuestion", question.Id.ToString(), actorUserId, null, ct);

        return new QuizQuestionPublicDto(
            question.Id, question.QuestionEn, question.QuestionAr, question.SortOrder,
            question.Options.OrderBy(o => o.SortOrder).Select(o => new QuizOptionPublicDto(o.Id, o.OptionEn, o.OptionAr, o.SortOrder)).ToList());
    }

    public async Task DeleteQuestionAsync(Guid questionId, Guid actorUserId, CancellationToken ct = default)
    {
        var question = await db.QuizQuestions.FirstOrDefaultAsync(q => q.Id == questionId, ct)
            ?? throw new NotFoundAppException("Question not found.", "السؤال غير موجود.");

        db.QuizQuestions.Remove(question);
        await db.SaveChangesAsync(ct);
        await auditLogger.LogAsync("QUIZ_QUESTION_DELETED", "QuizQuestion", questionId.ToString(), actorUserId, null, ct);
    }
}

public sealed class PasswordStatsService(AppDbContext db) : IPasswordStatsService
{
    public async Task RecordAsync(RecordPasswordStatRequest request, Guid? userId, CancellationToken ct = default)
    {
        // Strictly metadata ONLY — zero raw password storage!
        db.PasswordAuditStats.Add(new PasswordAuditStat
        {
            UserId = userId,
            Length = request.Length,
            EntropyBits = request.EntropyBits,
            StrengthLevel = request.StrengthLevel,
            HasUpper = request.HasUpper,
            HasLower = request.HasLower,
            HasDigit = request.HasDigit,
            HasSymbol = request.HasSymbol,
            CheckedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<PasswordStatSummaryDto> GetMySummaryAsync(Guid userId, CancellationToken ct = default)
    {
        var stats = await db.PasswordAuditStats
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CheckedAt)
            .ToListAsync(ct);

        if (stats.Count == 0)
        {
            return new PasswordStatSummaryDto(0, 0, 0, null, []);
        }

        return new PasswordStatSummaryDto(
            stats.Count,
            Math.Round(stats.Average(s => s.EntropyBits), 1),
            stats.Max(s => s.EntropyBits),
            stats[0].StrengthLevel,
            stats.Take(10).Select(s => new PasswordStatPointDto(s.Length, s.EntropyBits, s.StrengthLevel, s.CheckedAt)).ToList());
    }
}
