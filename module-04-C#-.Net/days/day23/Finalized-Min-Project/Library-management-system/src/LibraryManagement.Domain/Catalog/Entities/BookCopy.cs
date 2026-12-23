using LibraryManagement.Domain.Catalog.Enums;

namespace LibraryManagement.Domain.Catalog.Entities;

public sealed class BookCopy
{
    private BookCopy()
    {
    }

    public Guid Id { get; private set; }
    public Guid BookId { get; private set; }
    public string Barcode { get; private set; } = string.Empty;
    public CopyCondition Condition { get; private set; }
    public CopyStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset AcquiredAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public Book? Book { get; private set; }

    public static string NormalizeBarcode(string barcode) =>
        barcode.Trim().ToUpperInvariant();

    public static BookCopy Create(
        Guid bookId,
        string barcode,
        CopyCondition condition,
        string? notes,
        DateTimeOffset acquiredAt,
        DateTimeOffset createdAt)
    {
        if (bookId == Guid.Empty)
        {
            throw new ArgumentException("Book ID is required.", nameof(bookId));
        }

        if (string.IsNullOrWhiteSpace(barcode))
        {
            throw new ArgumentException("Barcode is required.", nameof(barcode));
        }

        return new BookCopy
        {
            Id = Guid.NewGuid(),
            BookId = bookId,
            Barcode = NormalizeBarcode(barcode),
            Condition = condition,
            Status = CopyStatus.Available,
            Notes = NormalizeOptional(notes),
            AcquiredAt = acquiredAt.ToUniversalTime(),
            CreatedAt = createdAt.ToUniversalTime()
        };
    }

    public void UpdateDetails(CopyCondition condition, string? notes)
    {
        Condition = condition;
        Notes = NormalizeOptional(notes);
    }

    public void SetStatus(CopyStatus status) => Status = status;

    public void SetCondition(CopyCondition condition) => Condition = condition;

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
