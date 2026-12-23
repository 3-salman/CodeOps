using System.Text.Json;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.Domain.Audit;
using LibraryManagement.Infrastructure.Persistence;

namespace LibraryManagement.Infrastructure.Audit;

public sealed class AuditLogger : IAuditLogger
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IClock _clock;

    public AuditLogger(ApplicationDbContext dbContext, IClock clock)
    {
        _dbContext = dbContext;
        _clock = clock;
    }

    public async Task LogAsync(
        Guid? actorUserId,
        string action,
        string entityType,
        string entityId,
        string? correlationId = null,
        object? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var log = new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = actorUserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            CorrelationId = correlationId,
            MetadataJson = metadata is null ? null : JsonSerializer.Serialize(metadata),
            OccurredAt = _clock.UtcNow
        };

        _dbContext.AuditLogs.Add(log);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
