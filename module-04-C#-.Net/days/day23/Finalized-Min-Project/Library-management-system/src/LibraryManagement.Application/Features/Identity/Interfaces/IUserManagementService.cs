using LibraryManagement.Application.Features.Identity.DTOs;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Identity.Interfaces;

public interface IUserManagementService
{
    Task<Result<PagedResponse<UserResponse>>> GetUsersAsync(
        PagedRequest pagination,
        CancellationToken cancellationToken = default);

    Task<Result<UserResponse>> GetUserByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result<UserResponse>> CreateUserAsync(
        CreateUserRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<UserResponse>> UpdateUserAsync(
        Guid id,
        UpdateUserRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    Task<Result<UserResponse>> UpdateUserStatusAsync(
        Guid id,
        UpdateUserStatusRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default);
}
