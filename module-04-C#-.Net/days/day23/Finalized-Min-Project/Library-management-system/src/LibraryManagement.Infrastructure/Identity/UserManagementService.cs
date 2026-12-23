using LibraryManagement.Application.Features.Identity.DTOs;
using LibraryManagement.Application.Features.Identity.Interfaces;
using LibraryManagement.Application.Features.Identity.Validators;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Pagination;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Infrastructure.Identity;

public sealed class UserManagementService : IUserManagementService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IClock _clock;
    private readonly IAuditLogger _auditLogger;

    public UserManagementService(
        UserManager<ApplicationUser> userManager,
        IClock clock,
        IAuditLogger auditLogger)
    {
        _userManager = userManager;
        _clock = clock;
        _auditLogger = auditLogger;
    }

    public async Task<Result<PagedResponse<UserResponse>>> GetUsersAsync(
        PagedRequest pagination,
        CancellationToken cancellationToken = default)
    {
        var page = pagination.Normalize();
        var query = _userManager.Users.AsNoTracking();
        var total = await query.CountAsync(cancellationToken);

        var users = await query
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.Email)
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        var items = new List<UserResponse>(users.Count);
        foreach (var user in users)
        {
            var roles = (await _userManager.GetRolesAsync(user)).OrderBy(r => r).ToList();
            items.Add(new UserResponse(user.Id, user.Email ?? string.Empty, user.FullName, user.IsActive, roles, user.CreatedAt));
        }

        return Result.Success(new PagedResponse<UserResponse>(items, page.Page, page.PageSize, total));
    }

    public async Task<Result<UserResponse>> GetUserByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return Result.Failure<UserResponse>(Error.NotFound("user_not_found", $"User '{id}' was not found."));
        }

        var roles = (await _userManager.GetRolesAsync(user)).OrderBy(r => r).ToList();
        return Result.Success(new UserResponse(user.Id, user.Email ?? string.Empty, user.FullName, user.IsActive, roles, user.CreatedAt));
    }

    public async Task<Result<UserResponse>> CreateUserAsync(
        CreateUserRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = IdentityRequestValidator.ValidateCreateUser(request);
        if (validationError is not null)
        {
            return Result.Failure<UserResponse>(validationError);
        }

        var email = request.Email.Trim();
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return Result.Failure<UserResponse>(Error.Conflict("email_exists", $"A user with email '{email}' already exists."));
        }

        var role = RoleNames.Normalize(request.Role)!;
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = request.FullName.Trim(),
            IsActive = true,
            CreatedAt = _clock.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var errors = createResult.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
            return Result.Failure<UserResponse>(Error.Validation("identity_create_failed", "Failed to create user.", errors));
        }

        await _userManager.AddToRoleAsync(user, role);
        await _auditLogger.LogAsync(actorUserId, "user.created", "User", user.Id.ToString(), correlationId, new { email, role }, cancellationToken);

        return Result.Success(new UserResponse(user.Id, email, user.FullName, user.IsActive, [role], user.CreatedAt));
    }

    public async Task<Result<UserResponse>> UpdateUserAsync(
        Guid id,
        UpdateUserRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = IdentityRequestValidator.ValidateUpdateUser(request);
        if (validationError is not null)
        {
            return Result.Failure<UserResponse>(validationError);
        }

        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return Result.Failure<UserResponse>(Error.NotFound("user_not_found", $"User '{id}' was not found."));
        }

        var targetRole = RoleNames.Normalize(request.Role)!;
        user.FullName = request.FullName.Trim();

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return Result.Failure<UserResponse>(Error.Failure("identity_update_failed", "Failed to update user."));
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
        }
        await _userManager.AddToRoleAsync(user, targetRole);

        await _auditLogger.LogAsync(actorUserId, "user.updated", "User", user.Id.ToString(), correlationId, new { fullName = user.FullName, role = targetRole }, cancellationToken);

        return Result.Success(new UserResponse(user.Id, user.Email ?? string.Empty, user.FullName, user.IsActive, [targetRole], user.CreatedAt));
    }

    public async Task<Result<UserResponse>> UpdateUserStatusAsync(
        Guid id,
        UpdateUserStatusRequest request,
        Guid actorUserId,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        if (id == actorUserId && !request.IsActive)
        {
            return Result.Failure<UserResponse>(Error.Conflict("cannot_deactivate_self", "You cannot deactivate your own account."));
        }

        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return Result.Failure<UserResponse>(Error.NotFound("user_not_found", $"User '{id}' was not found."));
        }

        user.IsActive = request.IsActive;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return Result.Failure<UserResponse>(Error.Failure("identity_update_failed", "Failed to update user status."));
        }

        var roles = (await _userManager.GetRolesAsync(user)).OrderBy(r => r).ToList();
        await _auditLogger.LogAsync(actorUserId, "user.status_updated", "User", user.Id.ToString(), correlationId, new { isActive = user.IsActive }, cancellationToken);

        return Result.Success(new UserResponse(user.Id, user.Email ?? string.Empty, user.FullName, user.IsActive, roles, user.CreatedAt));
    }
}
