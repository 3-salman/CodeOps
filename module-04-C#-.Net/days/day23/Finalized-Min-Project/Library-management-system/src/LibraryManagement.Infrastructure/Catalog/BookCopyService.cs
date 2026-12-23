using LibraryManagement.Application.Features.Catalog.DTOs;
using LibraryManagement.Application.Features.Catalog.Interfaces;
using LibraryManagement.Application.Features.Catalog.Validators;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Catalog.Entities;
using LibraryManagement.Domain.Catalog.Enums;
using LibraryManagement.Domain.Loans.Enums;
using LibraryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Catalog;

public sealed class BookCopyService : IBookCopyService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IClock _clock;
    private readonly IAuditLogger _auditLogger;

    public BookCopyService(ApplicationDbContext dbContext, IClock clock, IAuditLogger auditLogger)
    {
        _dbContext = dbContext;
        _clock = clock;
        _auditLogger = auditLogger;
    }

    public async Task<Result<PagedResponse<BookCopyResponse>>> GetCopiesAsync(
        BookCopyListFilter filter,
        CancellationToken cancellationToken = default)
    {
        var page = new PagedRequest(filter.Page, filter.PageSize).Normalize();

        var query = _dbContext.BookCopies
            .AsNoTracking()
            .Include(c => c.Book)
            .AsQueryable();

        if (filter.BookId.HasValue)
        {
            query = query.Where(c => c.BookId == filter.BookId.Value);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(c => c.Status == filter.Status.Value);
        }

        if (filter.Condition.HasValue)
        {
            query = query.Where(c => c.Condition == filter.Condition.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Barcode))
        {
            var normalized = BookCopy.NormalizeBarcode(filter.Barcode);
            query = query.Where(c => c.Barcode.Contains(normalized));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(c => c.Barcode)
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .Select(c => ToResponse(c))
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedResponse<BookCopyResponse>(items, page.Page, page.PageSize, total));
    }

    public async Task<Result<BookCopyResponse>> GetCopyByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var copy = await _dbContext.BookCopies
            .AsNoTracking()
            .Include(c => c.Book)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        return copy is null
            ? Result.Failure<BookCopyResponse>(Error.NotFound("copy_not_found", $"Book copy '{id}' was not found."))
            : Result.Success(ToResponse(copy));
    }

    public async Task<Result<BookCopyResponse>> CreateCopyAsync(
        CreateBookCopyRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = CatalogRequestValidator.ValidateCreateCopy(request);
        if (validationError is not null)
        {
            return Result.Failure<BookCopyResponse>(validationError);
        }

        var book = await _dbContext.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.BookId, cancellationToken);
        if (book is null)
        {
            return Result.Failure<BookCopyResponse>(Error.NotFound("book_not_found", $"Book '{request.BookId}' was not found."));
        }

        var normalizedBarcode = BookCopy.NormalizeBarcode(request.Barcode);
        if (await _dbContext.BookCopies.AnyAsync(c => c.Barcode == normalizedBarcode, cancellationToken))
        {
            return Result.Failure<BookCopyResponse>(Error.Conflict("barcode_exists", $"A copy with barcode '{normalizedBarcode}' already exists."));
        }

        var now = _clock.UtcNow;
        var copy = BookCopy.Create(request.BookId, normalizedBarcode, request.Condition, request.Notes, request.AcquiredAt ?? now, now);
        _dbContext.BookCopies.Add(copy);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (PostgresExceptionHelper.IsUniqueViolation(ex))
        {
            return Result.Failure<BookCopyResponse>(Error.Conflict("barcode_exists", $"A copy with barcode '{normalizedBarcode}' already exists."));
        }

        await _auditLogger.LogAsync(actorUserId, "copy.created", "BookCopy", copy.Id.ToString(), correlationId, new { copy.Barcode, copy.BookId }, cancellationToken);

        return Result.Success(new BookCopyResponse(
            copy.Id, copy.BookId, book.Title, book.Isbn, copy.Barcode, copy.Condition, copy.Status, copy.Notes, copy.AcquiredAt, copy.CreatedAt));
    }

    public async Task<Result<BookCopyResponse>> UpdateCopyAsync(
        Guid id,
        UpdateBookCopyRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var copy = await _dbContext.BookCopies
            .Include(c => c.Book)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (copy is null)
        {
            return Result.Failure<BookCopyResponse>(Error.NotFound("copy_not_found", $"Book copy '{id}' was not found."));
        }

        copy.UpdateDetails(request.Condition, request.Notes);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogger.LogAsync(actorUserId, "copy.updated", "BookCopy", copy.Id.ToString(), correlationId, new { copy.Condition }, cancellationToken);
        return Result.Success(ToResponse(copy));
    }

    public async Task<Result<BookCopyResponse>> UpdateCopyStatusAsync(
        Guid id,
        UpdateCopyStatusRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var copy = await _dbContext.BookCopies
            .Include(c => c.Book)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (copy is null)
        {
            return Result.Failure<BookCopyResponse>(Error.NotFound("copy_not_found", $"Book copy '{id}' was not found."));
        }

        if (request.Status == CopyStatus.Retired || request.Status == CopyStatus.Lost)
        {
            var hasOpenLoan = await _dbContext.Loans.AnyAsync(
                l => l.BookCopyId == id && (l.Status == LoanStatus.Active || l.Status == LoanStatus.Disputed),
                cancellationToken);
            if (hasOpenLoan)
            {
                return Result.Failure<BookCopyResponse>(
                    Error.Conflict("copy_has_active_loan", "Cannot retire or mark a copy lost while it has an active loan."));
            }
        }

        copy.SetStatus(request.Status);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogger.LogAsync(actorUserId, "copy.status_updated", "BookCopy", copy.Id.ToString(), correlationId, new { copy.Status }, cancellationToken);
        return Result.Success(ToResponse(copy));
    }

    private static BookCopyResponse ToResponse(BookCopy c) => new(
        c.Id,
        c.BookId,
        c.Book?.Title ?? string.Empty,
        c.Book?.Isbn ?? string.Empty,
        c.Barcode,
        c.Condition,
        c.Status,
        c.Notes,
        c.AcquiredAt,
        c.CreatedAt);
}
