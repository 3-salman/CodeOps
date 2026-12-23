namespace LibraryManagement.BuildingBlocks.Abstractions;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    IReadOnlyList<string> Roles { get; }
    string? CorrelationId { get; }
    bool IsAuthenticated { get; }
}
