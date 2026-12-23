using LibraryManagement.Application.Features.Catalog.DTOs;
using LibraryManagement.Application.Features.Catalog.Interfaces;
using LibraryManagement.Application.Features.Catalog.Validators;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Catalog.Entities;
using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Catalog;

public sealed class BookService : IBookService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IClock _clock;
    private readonly IAuditLogger _auditLogger;

    public BookService(ApplicationDbContext dbContext, IClock clock, IAuditLogger auditLogger)
    {
        _dbContext = dbContext;
        _clock = clock;
        _auditLogger = auditLogger;
    }

    public async Task<Result<PagedResponse<BookResponse>>> GetBooksAsync(
        BookListFilter filter,
        CancellationToken cancellationToken = default)
    {
        var page = new PagedRequest(filter.Page, filter.PageSize).Normalize();

        var query = _dbContext.Books
            .AsNoTracking()
            .Include(b => b.Category)
            .Include(b => b.Copies)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(b =>
                b.Title.ToLower().Contains(term) ||
                b.Author.ToLower().Contains(term) ||
                b.Isbn.ToLower().Contains(term));
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(b => b.CategoryId == filter.CategoryId.Value);
        }

        if (filter.Format.HasValue)
        {
            query = query.Where(b => b.Format == filter.Format.Value);
        }

        if (filter.AvailableOnly == true)
        {
            query = query.Where(b => b.Copies.Any(c => c.Status == CopyStatus.Available));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(b => b.Title)
            .ThenBy(b => b.Author)
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .Select(b => ToResponse(b))
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedResponse<BookResponse>(items, page.Page, page.PageSize, total));
    }

    public async Task<Result<BookResponse>> GetBookByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var book = await _dbContext.Books
            .AsNoTracking()
            .Include(b => b.Category)
            .Include(b => b.Copies)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        return book is null
            ? Result.Failure<BookResponse>(Error.NotFound("book_not_found", $"Book '{id}' was not found."))
            : Result.Success(ToResponse(book));
    }

    public async Task<Result<BookResponse>> CreateBookAsync(
        CreateBookRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = CatalogRequestValidator.ValidateBook(
            request.CategoryId,
            request.Isbn,
            request.Title,
            request.Author,
            request.Publisher,
            request.PublishedYear,
            request.Language,
            request.ReplacementCost,
            request.ShelfLocation,
            request.Summary,
            _clock.UtcNow.Year);

        if (validationError is not null)
        {
            return Result.Failure<BookResponse>(validationError);
        }

        var category = await _dbContext.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);
        if (category is null)
        {
            return Result.Failure<BookResponse>(Error.NotFound("category_not_found", $"Category '{request.CategoryId}' was not found."));
        }

        var normalizedIsbn = Book.NormalizeIsbn(request.Isbn);
        if (await _dbContext.Books.AnyAsync(b => b.Isbn == normalizedIsbn, cancellationToken))
        {
            return Result.Failure<BookResponse>(Error.Conflict("isbn_exists", $"A book with ISBN '{normalizedIsbn}' already exists."));
        }

        var book = Book.Create(
            request.CategoryId,
            normalizedIsbn,
            request.Title,
            request.Author,
            request.Publisher,
            request.PublishedYear,
            request.Language,
            request.Format,
            request.ReplacementCost,
            request.ShelfLocation,
            request.Summary,
            _clock.UtcNow);

        _dbContext.Books.Add(book);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (PostgresExceptionHelper.IsUniqueViolation(ex))
        {
            return Result.Failure<BookResponse>(Error.Conflict("isbn_exists", $"A book with ISBN '{normalizedIsbn}' already exists."));
        }

        await _auditLogger.LogAsync(actorUserId, "book.created", "Book", book.Id.ToString(), correlationId, new { book.Isbn, book.Title }, cancellationToken);

        return Result.Success(new BookResponse(
            book.Id, book.CategoryId, category.Name, book.Isbn, book.Title, book.Author, book.Publisher,
            book.PublishedYear, book.Language, book.Format, book.ReplacementCost, book.ShelfLocation,
            book.Summary, 0, 0, book.CreatedAt));
    }

    public async Task<Result<BookResponse>> UpdateBookAsync(
        Guid id,
        UpdateBookRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = CatalogRequestValidator.ValidateBook(
            request.CategoryId,
            request.Isbn,
            request.Title,
            request.Author,
            request.Publisher,
            request.PublishedYear,
            request.Language,
            request.ReplacementCost,
            request.ShelfLocation,
            request.Summary,
            _clock.UtcNow.Year);

        if (validationError is not null)
        {
            return Result.Failure<BookResponse>(validationError);
        }

        var book = await _dbContext.Books
            .Include(b => b.Copies)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (book is null)
        {
            return Result.Failure<BookResponse>(Error.NotFound("book_not_found", $"Book '{id}' was not found."));
        }

        var category = await _dbContext.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);
        if (category is null)
        {
            return Result.Failure<BookResponse>(Error.NotFound("category_not_found", $"Category '{request.CategoryId}' was not found."));
        }

        var normalizedIsbn = Book.NormalizeIsbn(request.Isbn);
        if (await _dbContext.Books.AnyAsync(b => b.Id != id && b.Isbn == normalizedIsbn, cancellationToken))
        {
            return Result.Failure<BookResponse>(Error.Conflict("isbn_exists", $"A book with ISBN '{normalizedIsbn}' already exists."));
        }

        book.Update(
            request.CategoryId,
            normalizedIsbn,
            request.Title,
            request.Author,
            request.Publisher,
            request.PublishedYear,
            request.Language,
            request.Format,
            request.ReplacementCost,
            request.ShelfLocation,
            request.Summary);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (PostgresExceptionHelper.IsUniqueViolation(ex))
        {
            return Result.Failure<BookResponse>(Error.Conflict("isbn_exists", $"A book with ISBN '{normalizedIsbn}' already exists."));
        }

        await _auditLogger.LogAsync(actorUserId, "book.updated", "Book", book.Id.ToString(), correlationId, new { book.Isbn, book.Title }, cancellationToken);

        return Result.Success(new BookResponse(
            book.Id, book.CategoryId, category.Name, book.Isbn, book.Title, book.Author, book.Publisher,
            book.PublishedYear, book.Language, book.Format, book.ReplacementCost, book.ShelfLocation,
            book.Summary, book.Copies.Count, book.Copies.Count(c => c.Status == CopyStatus.Available), book.CreatedAt));
    }

    private static BookResponse ToResponse(Book b) => new(
        b.Id,
        b.CategoryId,
        b.Category?.Name ?? string.Empty,
        b.Isbn,
        b.Title,
        b.Author,
        b.Publisher,
        b.PublishedYear,
        b.Language,
        b.Format,
        b.ReplacementCost,
        b.ShelfLocation,
        b.Summary,
        b.Copies.Count,
        b.Copies.Count(c => c.Status == CopyStatus.Available),
        b.CreatedAt);
}
