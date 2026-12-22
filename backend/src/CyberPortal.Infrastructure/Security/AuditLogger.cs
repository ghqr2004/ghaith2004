using System.Text.Json;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Domain.Entities.Governance;
using CyberPortal.Infrastructure.Persistence;

namespace CyberPortal.Infrastructure.Security;

public sealed class AuditLogger(
    AppDbContext db,
    ICurrentUserService currentUser) : IAuditLogger
{
    public async Task LogAsync(
        string action,
        string entityType,
        string? entityId = null,
        Guid? actorUserId = null,
        object? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var log = new AuditLog
        {
            ActorUserId = actorUserId ?? currentUser.UserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            IpAddress = currentUser.IpAddress,
            MetadataJson = metadata is null ? null : JsonSerializer.Serialize(metadata),
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.AuditLogs.Add(log);
        await db.SaveChangesAsync(cancellationToken);
    }
}
