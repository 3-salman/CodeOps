namespace LibraryManagement.BuildingBlocks.Pagination;

public sealed record PagedRequest(int Page = 1, int PageSize = 20)
{
    public const int MaxPageSize = 100;

    public PagedRequest Normalize()
    {
        var normalizedPage = Page < 1 ? 1 : Page;
        var normalizedSize = PageSize switch
        {
            < 1 => 20,
            > MaxPageSize => MaxPageSize,
            _ => PageSize
        };

        return new PagedRequest(normalizedPage, normalizedSize);
    }
}

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
