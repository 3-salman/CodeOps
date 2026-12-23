using LibraryManagement.Application.Features.Identity.DTOs;
using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.BuildingBlocks.Validation;
using LibraryManagement.Domain.Identity;

namespace LibraryManagement.Application.Features.Identity.Validators;

public static class IdentityRequestValidator
{
    public static Error? ValidateLogin(LoginRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (!EmailValidationHelper.IsValid(request.Email))
        {
            errors["email"] = ["A valid email address is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            errors["password"] = ["Password is required."];
        }

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more login fields are invalid.", errors)
            : null;
    }

    public static Error? ValidateCreateUser(CreateUserRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (!EmailValidationHelper.IsValid(request.Email))
        {
            errors["email"] = ["A valid email address is required."];
        }

        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 150)
        {
            errors["fullName"] = ["Full name is required and must be at most 150 characters."];
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            errors["password"] = ["Password must be at least 8 characters long."];
        }

        if (!RoleNames.IsValid(request.Role))
        {
            errors["role"] = [$"Role must be one of: {string.Join(", ", RoleNames.All)}."];
        }

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more user fields are invalid.", errors)
            : null;
    }

    public static Error? ValidateUpdateUser(UpdateUserRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 150)
        {
            errors["fullName"] = ["Full name is required and must be at most 150 characters."];
        }

        if (!RoleNames.IsValid(request.Role))
        {
            errors["role"] = [$"Role must be one of: {string.Join(", ", RoleNames.All)}."];
        }

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more user fields are invalid.", errors)
            : null;
    }
}
