namespace CyberPortal.Application.Common;

public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }
    public string? MessageAr { get; }
    public IDictionary<string, string[]>? Errors { get; }

    protected AppException(
        int statusCode,
        string errorCode,
        string messageEn,
        string? messageAr = null,
        IDictionary<string, string[]>? errors = null)
        : base(messageEn)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        MessageAr = messageAr;
        Errors = errors;
    }
}

public sealed class BadRequestException(string messageEn, string? messageAr = null, IDictionary<string, string[]>? errors = null)
    : AppException(400, "BAD_REQUEST", messageEn, messageAr, errors);

public sealed class UnauthorizedAppException(string messageEn = "Authentication required.", string? messageAr = "يرجى تسجيل الدخول أولاً.")
    : AppException(401, "UNAUTHORIZED", messageEn, messageAr);

public sealed class ForbiddenAppException(string messageEn = "You do not have permission to perform this action.", string? messageAr = "ليس لديك صلاحية لتنفيذ هذا الإجراء.")
    : AppException(403, "FORBIDDEN", messageEn, messageAr);

public sealed class NotFoundAppException(string messageEn, string? messageAr = null)
    : AppException(404, "NOT_FOUND", messageEn, messageAr);

public sealed class ConflictAppException(string messageEn, string? messageAr = null)
    : AppException(409, "CONFLICT", messageEn, messageAr);
