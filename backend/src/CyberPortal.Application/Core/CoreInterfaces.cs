using CyberPortal.Application.Common;

namespace CyberPortal.Application.Core;

public interface IUserProfileService
{
    Task<UserProfileDto> GetMyProfileAsync(Guid userId, CancellationToken ct = default);
    Task<UserProfileDto> UpdateMyProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct = default);
    Task<UserLookupDto> LookupByUsernameAsync(string username, CancellationToken ct = default);
}

public interface IChecklistService
{
    Task<IReadOnlyList<ChecklistCategoryDto>> GetAllAsync(Guid? userId, CancellationToken ct = default);
    Task<ChecklistProgressDto> GetProgressAsync(Guid userId, CancellationToken ct = default);
    Task<ChecklistProgressDto> ToggleItemAsync(Guid userId, Guid itemId, bool? isCompleted, CancellationToken ct = default);
    Task<ChecklistProgressDto> ResetAsync(Guid userId, CancellationToken ct = default);
    Task<ChecklistItemDto> CreateItemAsync(CreateChecklistItemRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<ChecklistItemDto> UpdateItemAsync(Guid itemId, UpdateChecklistItemRequest request, Guid actorUserId, CancellationToken ct = default);
    Task DeleteItemAsync(Guid itemId, Guid actorUserId, CancellationToken ct = default);
}

public interface IScamService
{
    Task<IReadOnlyList<ScamCategoryDto>> GetCategoriesAsync(CancellationToken ct = default);
    Task<PagedResult<ScamArticleDto>> GetArticlesAsync(ScamQuery query, CancellationToken ct = default);
    Task<ScamArticleDto> GetArticleByIdAsync(Guid id, bool includeUnpublished, CancellationToken ct = default);
    Task<ScamArticleDto> CreateArticleAsync(SaveScamArticleRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<ScamArticleDto> UpdateArticleAsync(Guid id, SaveScamArticleRequest request, Guid actorUserId, CancellationToken ct = default);
    Task DeleteArticleAsync(Guid id, Guid actorUserId, CancellationToken ct = default);
}

public interface IQuizService
{
    Task<IReadOnlyList<QuizSummaryDto>> GetQuizzesAsync(CancellationToken ct = default);
    Task<QuizDetailDto> GetQuizBySlugAsync(string slug, CancellationToken ct = default);
    Task<SubmitQuizResponse> SubmitQuizAsync(string slug, SubmitQuizRequest request, Guid? userId, CancellationToken ct = default);
    Task<IReadOnlyList<QuizAttemptSummaryDto>> GetMyAttemptsAsync(Guid userId, CancellationToken ct = default);
    Task<QuizAttemptDetailDto> GetMyAttemptDetailAsync(Guid userId, Guid attemptId, CancellationToken ct = default);
    Task<QuizQuestionPublicDto> AddQuestionAsync(string slug, SaveQuizQuestionRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<QuizQuestionPublicDto> UpdateQuestionAsync(Guid questionId, SaveQuizQuestionRequest request, Guid actorUserId, CancellationToken ct = default);
    Task DeleteQuestionAsync(Guid questionId, Guid actorUserId, CancellationToken ct = default);
}

public interface IPasswordStatsService
{
    Task RecordAsync(RecordPasswordStatRequest request, Guid? userId, CancellationToken ct = default);
    Task<PasswordStatSummaryDto> GetMySummaryAsync(Guid userId, CancellationToken ct = default);
}
