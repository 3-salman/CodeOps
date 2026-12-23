namespace LibraryManagement.Application.Features.Identity.DTOs;

public sealed record UserResponse(
    Guid Id,
    string Email,
    string FullName,
    bool IsActive,
    IReadOnlyList<string> Roles,
    DateTimeOffset CreatedAt);

public sealed record CreateUserRequest(
    string Email,
    string FullName,
    string Password,
    string Role);

public sealed record UpdateUserRequest(
    string FullName,
    string Role);

public sealed record UpdateUserStatusRequest(bool IsActive);
