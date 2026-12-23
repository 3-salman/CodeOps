namespace LibraryManagement.BuildingBlocks.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
