using LibraryManagement.Domain.Catalog.Enums;

namespace LibraryManagement.Domain.Catalog.Entities;

public sealed class Book
{
    private Book()
    {
    }

    public Guid Id { get; private set; }
    public Guid CategoryId { get; private set; }
    public string Isbn { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Author { get; private set; } = string.Empty;
    public string? Publisher { get; private set; }
    public int PublishedYear { get; private set; }
    public string Language { get; private set; } = "English";
    public BookFormat Format { get; private set; }
    public decimal ReplacementCost { get; private set; }
    public string? ShelfLocation { get; private set; }
    public string? Summary { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public Category? Category { get; private set; }
    public ICollection<BookCopy> Copies { get; private set; } = [];

    public static string NormalizeIsbn(string isbn) =>
        isbn.Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Trim()
            .ToUpperInvariant();

    public static Book Create(
        Guid categoryId,
        string isbn,
        string title,
        string author,
        string? publisher,
        int publishedYear,
        string language,
        BookFormat format,
        decimal replacementCost,
        string? shelfLocation,
        string? summary,
        DateTimeOffset createdAt)
    {
        if (categoryId == Guid.Empty)
        {
            throw new ArgumentException("Category ID is required.", nameof(categoryId));
        }

        if (string.IsNullOrWhiteSpace(isbn))
        {
            throw new ArgumentException("ISBN is required.", nameof(isbn));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Book title is required.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(author))
        {
            throw new ArgumentException("Author is required.", nameof(author));
        }

        if (replacementCost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(replacementCost), "Replacement cost must be positive.");
        }

        return new Book
        {
            Id = Guid.NewGuid(),
            CategoryId = categoryId,
            Isbn = NormalizeIsbn(isbn),
            Title = title.Trim(),
            Author = author.Trim(),
            Publisher = NormalizeOptional(publisher),
            PublishedYear = publishedYear,
            Language = string.IsNullOrWhiteSpace(language) ? "English" : language.Trim(),
            Format = format,
            ReplacementCost = decimal.Round(replacementCost, 2, MidpointRounding.AwayFromZero),
            ShelfLocation = NormalizeOptional(shelfLocation),
            Summary = NormalizeOptional(summary),
            CreatedAt = createdAt.ToUniversalTime()
        };
    }

    public void Update(
        Guid categoryId,
        string isbn,
        string title,
        string author,
        string? publisher,
        int publishedYear,
        string language,
        BookFormat format,
        decimal replacementCost,
        string? shelfLocation,
        string? summary)
    {
        if (categoryId == Guid.Empty)
        {
            throw new ArgumentException("Category ID is required.", nameof(categoryId));
        }

        if (string.IsNullOrWhiteSpace(isbn))
        {
            throw new ArgumentException("ISBN is required.", nameof(isbn));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Book title is required.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(author))
        {
            throw new ArgumentException("Author is required.", nameof(author));
        }

        if (replacementCost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(replacementCost), "Replacement cost must be positive.");
        }

        CategoryId = categoryId;
        Isbn = NormalizeIsbn(isbn);
        Title = title.Trim();
        Author = author.Trim();
        Publisher = NormalizeOptional(publisher);
        PublishedYear = publishedYear;
        Language = string.IsNullOrWhiteSpace(language) ? "English" : language.Trim();
        Format = format;
        ReplacementCost = decimal.Round(replacementCost, 2, MidpointRounding.AwayFromZero);
        ShelfLocation = NormalizeOptional(shelfLocation);
        Summary = NormalizeOptional(summary);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
