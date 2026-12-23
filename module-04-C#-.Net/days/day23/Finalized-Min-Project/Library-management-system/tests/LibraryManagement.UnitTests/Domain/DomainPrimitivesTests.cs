using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Identity;

namespace LibraryManagement.UnitTests.Domain;

public sealed class DomainPrimitivesTests
{
    [Fact]
    public void Result_SuccessAndFailure_ShouldEnforceInvariants()
    {
        var ok = Result.Success(42);
        Assert.True(ok.IsSuccess);
        Assert.False(ok.IsFailure);
        Assert.Equal(42, ok.Value);

        var err = Error.NotFound("item_missing", "Not found");
        var fail = Result.Failure<int>(err);
        Assert.True(fail.IsFailure);
        Assert.Equal(err, fail.Error);
        Assert.Throws<InvalidOperationException>(() => fail.Value);
    }

    [Fact]
    public void PagedRequest_Normalize_ShouldClampBounds()
    {
        var normalized = new PagedRequest(0, 500).Normalize();
        Assert.Equal(1, normalized.Page);
        Assert.Equal(PagedRequest.MaxPageSize, normalized.PageSize);

        var response = new PagedResponse<string>(["a", "b"], 1, 20, 45);
        Assert.Equal(3, response.TotalPages);
    }

    [Theory]
    [InlineData("admin", "Admin")]
    [InlineData("LIBRARIAN", "Librarian")]
    [InlineData("Assistant", "Assistant")]
    public void RoleNames_Normalize_ShouldReturnCanonicalName(string input, string expected)
    {
        Assert.True(RoleNames.IsValid(input));
        Assert.Equal(expected, RoleNames.Normalize(input));
    }

    [Fact]
    public void RoleNames_Invalid_ShouldReturnNull()
    {
        Assert.False(RoleNames.IsValid("SuperUser"));
        Assert.Null(RoleNames.Normalize("SuperUser"));
    }
}
