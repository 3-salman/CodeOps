using LibraryManagement.Application.Features.Identity.DTOs;
using LibraryManagement.Application.Features.Identity.Interfaces;
using LibraryManagement.Application.Features.Identity.Validators;
using LibraryManagement.BuildingBlocks.Abstractions;
using LibraryManagement.BuildingBlocks.Results;
using Microsoft.AspNetCore.Identity;

namespace LibraryManagement.Infrastructure.Identity;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IAuditLogger _auditLogger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        IJwtTokenGenerator jwtTokenGenerator,
        IAuditLogger auditLogger)
    {
        _userManager = userManager;
        _jwtTokenGenerator = jwtTokenGenerator;
        _auditLogger = auditLogger;
    }

    public async Task<Result<LoginResponse>> LoginAsync(
        LoginRequest request,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var validationError = IdentityRequestValidator.ValidateLogin(request);
        if (validationError is not null)
        {
            return Result.Failure<LoginResponse>(validationError);
        }

        var normalizedEmail = request.Email.Trim();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user is null)
        {
            await _auditLogger.LogAsync(null, "auth.login_failed", "User", normalizedEmail, correlationId, new { reason = "user_not_found" }, cancellationToken);
            return Result.Failure<LoginResponse>(Error.Unauthorized("invalid_credentials", "Invalid email or password."));
        }

        if (!user.IsActive)
        {
            await _auditLogger.LogAsync(user.Id, "auth.login_failed", "User", user.Id.ToString(), correlationId, new { reason = "user_inactive" }, cancellationToken);
            return Result.Failure<LoginResponse>(Error.Forbidden("account_inactive", "This staff account is deactivated."));
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await _auditLogger.LogAsync(user.Id, "auth.login_failed", "User", user.Id.ToString(), correlationId, new { reason = "invalid_password" }, cancellationToken);
            return Result.Failure<LoginResponse>(Error.Unauthorized("invalid_credentials", "Invalid email or password."));
        }

        var roles = (await _userManager.GetRolesAsync(user)).OrderBy(r => r).ToList();
        var token = _jwtTokenGenerator.GenerateToken(user.Id, user.Email ?? normalizedEmail, user.FullName, roles);

        await _auditLogger.LogAsync(user.Id, "auth.login_succeeded", "User", user.Id.ToString(), correlationId, new { roles }, cancellationToken);

        return Result.Success(new LoginResponse(
            token.AccessToken,
            token.ExpiresAtUtc,
            new AuthenticatedUserResponse(
                user.Id,
                user.Email ?? normalizedEmail,
                user.FullName,
                user.IsActive,
                roles)));
    }

    public async Task<Result<AuthenticatedUserResponse>> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Result.Failure<AuthenticatedUserResponse>(Error.NotFound("user_not_found", "User account was not found."));
        }

        var roles = (await _userManager.GetRolesAsync(user)).OrderBy(r => r).ToList();
        return Result.Success(new AuthenticatedUserResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            user.IsActive,
            roles));
    }
}
