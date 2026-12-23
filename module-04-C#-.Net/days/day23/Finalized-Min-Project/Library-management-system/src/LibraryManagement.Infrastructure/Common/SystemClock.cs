using LibraryManagement.BuildingBlocks.Abstractions;

namespace LibraryManagement.Infrastructure.Common;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
