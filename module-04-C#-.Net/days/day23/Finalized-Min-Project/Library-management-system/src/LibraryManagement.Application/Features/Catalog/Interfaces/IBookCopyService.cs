using LibraryManagement.Application.Features.Catalog.DTOs;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Catalog.Interfaces;

public interface IBookCopyService
{
    Task<Result<PagedResponse<BookCopyResponse>>> GetCopiesAsync(
        BookCopyListFilter filter,
        CancellationToken cancellationToken = default);

    Task<Result<BookCopyResponse>> GetCopyByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<BookCopyResponse>> CreateCopyAsync(
        CreateBookCopyRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<BookCopyResponse>> UpdateCopyAsync(
        Guid id,
        UpdateBookCopyRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<BookCopyResponse>> UpdateCopyStatusAsync(
        Guid id,
        UpdateCopyStatusRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);
}
