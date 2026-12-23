using LibraryManagement.Application.Features.Catalog.DTOs;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Catalog.Interfaces;

public interface ICategoryService
{
    Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoriesAsync(
        bool includeInactive = true,
        CancellationToken cancellationToken = default);

    Task<Result<CategoryResponse>> GetCategoryByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<CategoryResponse>> CreateCategoryAsync(
        CreateCategoryRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<CategoryResponse>> UpdateCategoryAsync(
        Guid id,
        UpdateCategoryRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);
}
