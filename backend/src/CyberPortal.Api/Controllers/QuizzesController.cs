using CyberPortal.Api.Authorization;
using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Application.Core;
using CyberPortal.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberPortal.Api.Controllers;

public sealed class QuizzesController(
    IQuizService quizService,
    ICurrentUserService currentUser) : BaseApiController
{
    /// <summary>Lists all active cybersecurity quizzes.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<QuizSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQuizzes(CancellationToken ct)
    {
        return Ok(ApiResponse<IReadOnlyList<QuizSummaryDto>>.Ok(await quizService.GetQuizzesAsync(ct)));
    }

    /// <summary>Gets quiz questions and options WITHOUT exposing which option is correct.</summary>
    [HttpGet("{slug}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<QuizDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQuiz(string slug, CancellationToken ct)
    {
        return Ok(ApiResponse<QuizDetailDto>.Ok(await quizService.GetQuizBySlugAsync(slug, ct)));
    }

    /// <summary>Grades quiz answers server-side and saves the attempt if authenticated.</summary>
    [HttpPost("{slug}/submit")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<SubmitQuizResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Submit(string slug, [FromBody] SubmitQuizRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var result = await quizService.SubmitQuizAsync(slug, request, currentUser.UserId, ct);
        return Ok(ApiResponse<SubmitQuizResponse>.Ok(result, "Quiz evaluated."));
    }

    /// <summary>Lists the authenticated user's past quiz attempts.</summary>
    [HttpGet("attempts/me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<QuizAttemptSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyAttempts(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        return Ok(ApiResponse<IReadOnlyList<QuizAttemptSummaryDto>>.Ok(await quizService.GetMyAttemptsAsync(userId, ct)));
    }

    /// <summary>Gets detailed breakdown for one of the authenticated user's own quiz attempts.</summary>
    [HttpGet("attempts/me/{attemptId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<QuizAttemptDetailDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyAttemptDetail(Guid attemptId, CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException();
        return Ok(ApiResponse<QuizAttemptDetailDto>.Ok(await quizService.GetMyAttemptDetailAsync(userId, attemptId, ct)));
    }

    /// <summary>Adds a new question to a quiz (Moderator / SuperAdmin).</summary>
    [HttpPost("{slug}/questions")]
    [HasPermission(PermissionCodes.QuizzesWrite)]
    [ProducesResponseType(typeof(ApiResponse<QuizQuestionPublicDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddQuestion(string slug, [FromBody] SaveQuizQuestionRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var created = await quizService.AddQuestionAsync(slug, request, actorId, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<QuizQuestionPublicDto>.Ok(created, "Question added."));
    }

    /// <summary>Updates a quiz question and replaces its options (Moderator / SuperAdmin).</summary>
    [HttpPut("questions/{questionId:guid}")]
    [HasPermission(PermissionCodes.QuizzesWrite)]
    [ProducesResponseType(typeof(ApiResponse<QuizQuestionPublicDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateQuestion(Guid questionId, [FromBody] SaveQuizQuestionRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        var updated = await quizService.UpdateQuestionAsync(questionId, request, actorId, ct);
        return Ok(ApiResponse<QuizQuestionPublicDto>.Ok(updated, "Question updated."));
    }

    /// <summary>Deletes a quiz question (Moderator / SuperAdmin).</summary>
    [HttpDelete("questions/{questionId:guid}")]
    [HasPermission(PermissionCodes.QuizzesWrite)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteQuestion(Guid questionId, CancellationToken ct)
    {
        var actorId = currentUser.UserId ?? throw new UnauthorizedAppException();
        await quizService.DeleteQuestionAsync(questionId, actorId, ct);
        return Ok(ApiResponse<object>.Ok(new { deleted = true }, "Question deleted."));
    }
}
