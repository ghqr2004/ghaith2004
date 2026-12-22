using System.Text.Json;
using CyberPortal.Application.Common;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace CyberPortal.Api.Middleware;

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger,
    IHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            logger.LogWarning(ex, "Handled application exception ({ErrorCode}) on {Path}", ex.ErrorCode, context.Request.Path);
            await WriteProblemAsync(
                context,
                statusCode: ex.StatusCode,
                title: ex.ErrorCode,
                detail: ex.Message,
                messageAr: ex.MessageAr,
                errors: ex.Errors);
        }
        catch (ValidationException ex)
        {
            var errors = ex.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage).ToArray());

            await WriteProblemAsync(
                context,
                statusCode: StatusCodes.Status400BadRequest,
                title: "VALIDATION_ERROR",
                detail: "One or more validation errors occurred.",
                messageAr: "توجد أخطاء في البيانات المدخلة.",
                errors: errors);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
            var detail = environment.IsDevelopment()
                ? ex.Message
                : "An unexpected server error occurred. Please try again later.";

            await WriteProblemAsync(
                context,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "INTERNAL_SERVER_ERROR",
                detail: detail,
                messageAr: "حدث خطأ غير متوقع في الخادم. يرجى المحاولة لاحقاً.");
        }
    }

    private static async Task WriteProblemAsync(
        HttpContext context,
        int statusCode,
        string title,
        string detail,
        string? messageAr = null,
        IDictionary<string, string[]>? errors = null)
    {
        if (context.Response.HasStarted) return;

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;
        if (!string.IsNullOrWhiteSpace(messageAr))
            problem.Extensions["messageAr"] = messageAr;
        if (errors is { Count: > 0 })
            problem.Extensions["errors"] = errors;

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }
}
