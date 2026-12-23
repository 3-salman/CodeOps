using LibraryManagement.Domain.Catalog.Enums;

namespace LibraryManagement.Application.Features.Catalog.DTOs;

public sealed record CategoryResponse(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt);

public sealed record CreateCategoryRequest(string Name, string? Description);

public sealed record UpdateCategoryRequest(string Name, string? Description, bool IsActive);

public sealed record BookResponse(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string Isbn,
    string Title,
    string Author,
    string? Publisher,
    int PublishedYear,
    string Language,
    BookFormat Format,
    decimal ReplacementCost,
    string? ShelfLocation,
    string? Summary,
    int TotalCopies,
    int AvailableCopies,
    DateTimeOffset CreatedAt);

public sealed record CreateBookRequest(
    Guid CategoryId,
    string Isbn,
    string Title,
    string Author,
    string? Publisher,
    int PublishedYear,
    string Language,
    BookFormat Format,
    decimal ReplacementCost,
    string? ShelfLocation,
    string? Summary);

public sealed record UpdateBookRequest(
    Guid CategoryId,
    string Isbn,
    string Title,
    string Author,
    string? Publisher,
    int PublishedYear,
    string Language,
    BookFormat Format,
    decimal ReplacementCost,
    string? ShelfLocation,
    string? Summary);

public sealed record BookListFilter(
    string? Search = null,
    Guid? CategoryId = null,
    BookFormat? Format = null,
    bool? AvailableOnly = null,
    int Page = 1,
    int PageSize = 20);

public sealed record BookCopyResponse(
    Guid Id,
    Guid BookId,
    string BookTitle,
    string Isbn,
    string Barcode,
    CopyCondition Condition,
    CopyStatus Status,
    string? Notes,
    DateTimeOffset AcquiredAt,
    DateTimeOffset CreatedAt);

public sealed record CreateBookCopyRequest(
    Guid BookId,
    string Barcode,
    CopyCondition Condition,
    string? Notes,
    DateTimeOffset? AcquiredAt = null);

public sealed record UpdateBookCopyRequest(
    CopyCondition Condition,
    string? Notes);

public sealed record UpdateCopyStatusRequest(CopyStatus Status);

public sealed record BookCopyListFilter(
    Guid? BookId = null,
    CopyStatus? Status = null,
    CopyCondition? Condition = null,
    string? Barcode = null,
    int Page = 1,
    int PageSize = 20);
