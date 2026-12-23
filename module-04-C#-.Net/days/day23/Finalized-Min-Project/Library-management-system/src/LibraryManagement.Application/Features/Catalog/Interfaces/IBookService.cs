using LibraryManagement.Application.Features.Catalog.DTOs;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Catalog.Interfaces;

public interface IBookService
{
    Task<Result<PagedResponse<BookResponse>>> GetBooksAsync(
        BookListFilter filter,
        CancellationToken cancellationToken = default);

    Task<Result<BookResponse>> GetBookByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<BookResponse>> CreateBookAsync(
        CreateBookRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<BookResponse>> UpdateBookAsync(
        Guid id,
        UpdateBookRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);
}
