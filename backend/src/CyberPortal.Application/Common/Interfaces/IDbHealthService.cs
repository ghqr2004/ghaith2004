namespace CyberPortal.Application.Common.Interfaces;

public sealed record DbHealthStatus(
    bool IsConnected,
    string DatabaseProvider,
    long LatencyMs,
    string? ServerVersion,
    string? ErrorSummary);

public interface IDbHealthService
{
    Task<DbHealthStatus> CheckAsync(CancellationToken cancellationToken = default);
}
