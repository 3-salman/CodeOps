using LibraryManagement.Domain.Catalog.Entities;
using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Members.Entities;
using LibraryManagement.Domain.Members.Enums;

namespace LibraryManagement.UnitTests.Domain;

public sealed class CatalogAndMemberDomainTests
{
    [Fact]
    public void Book_Create_ShouldNormalizeIsbnAndRoundCost()
    {
        var now = DateTimeOffset.UtcNow;
        var book = Book.Create(
            Guid.NewGuid(),
            "978-0-13-235088-4 ",
            "Clean Code",
            "Robert C. Martin",
            "Prentice Hall",
            2008,
            "English",
            BookFormat.Paperback,
            1800.456m,
            "T-101",
            "Classic",
            now);

        Assert.Equal("9780132350884", book.Isbn);
        Assert.Equal(1800.46m, book.ReplacementCost);
    }

    [Fact]
    public void BookCopy_NormalizeBarcode_ShouldTrimAndUppercase()
    {
        var copy = BookCopy.Create(Guid.NewGuid(), " lib-cc-001 ", CopyCondition.New, null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        Assert.Equal("LIB-CC-001", copy.Barcode);
        Assert.Equal(CopyStatus.Available, copy.Status);
    }

    [Fact]
    public void Member_CanBorrowOn_ShouldRespectStatusAndExpiry()
    {
        var now = new DateTimeOffset(2026, 6, 15, 10, 0, 0, TimeSpan.Zero);
        var member = Member.Create(
            "mem-100", "Sara Tadesse", "+251911000111", "Sara@Example.com",
            "Addis Ababa", MembershipTier.Faculty, new DateOnly(2026, 6, 15), now);

        Assert.Equal("MEM-100", member.CardNumber);
        Assert.Equal("sara@example.com", member.Email);
        Assert.True(member.CanBorrowOn(now));
        Assert.Equal(10, member.GetMaxActiveLoans(5));

        member.SetStatus(MembershipStatus.Suspended);
        Assert.False(member.CanBorrowOn(now));
    }
}
