namespace LibraryManagement.BuildingBlocks.Abstractions;

public interface IAuditLogger
{
    Task LogAsync(
        Guid? actorUserId,
        string action,
        string entityType,
        string entityId,
        string? correlationId = null,
        object? metadata = null,
        CancellationToken cancellationToken = default);
}
