namespace CyberPortal.Application.Common;

public sealed record ApiResponse<T>(
    bool Success,
    string Message,
    T? Data = default,
    string? TraceId = null)
{
    public static ApiResponse<T> Ok(T data, string message = "OK") =>
        new(true, message, data);

    public static ApiResponse<T> Fail(string message, string? traceId = null) =>
        new(false, message, default, traceId);
}

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNext => Page < TotalPages;
    public bool HasPrevious => Page > 1;
}
