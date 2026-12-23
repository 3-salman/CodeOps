using LibraryManagement.BuildingBlocks.Results;
using LibraryManagement.BuildingBlocks.Validation;

namespace LibraryManagement.Application.Features.Members.Validators;

public static class MemberRequestValidator
{
    public static Error? ValidateCreate(
        string cardNumber,
        string fullName,
        string phone,
        string email,
        string? address,
        DateOnly membershipExpiry,
        DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(cardNumber) || cardNumber.Trim().Length > 40)
        {
            errors["cardNumber"] = ["Card number is required and must be at most 40 characters."];
        }

        ValidateCommon(errors, fullName, phone, email, address, membershipExpiry, today);

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more member fields are invalid.", errors)
            : null;
    }

    public static Error? ValidateUpdate(
        string fullName,
        string phone,
        string email,
        string? address,
        DateOnly membershipExpiry,
        DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();
        ValidateCommon(errors, fullName, phone, email, address, membershipExpiry, today);

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more member fields are invalid.", errors)
            : null;
    }

    private static void ValidateCommon(
        Dictionary<string, string[]> errors,
        string fullName,
        string phone,
        string email,
        string? address,
        DateOnly membershipExpiry,
        DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length > 150)
        {
            errors["fullName"] = ["Full name is required and must be at most 150 characters."];
        }

        if (string.IsNullOrWhiteSpace(phone) || phone.Trim().Length > 30)
        {
            errors["phone"] = ["Phone number is required and must be at most 30 characters."];
        }

        if (!EmailValidationHelper.IsValid(email))
        {
            errors["email"] = ["A valid email address is required."];
        }

        if (address is not null && address.Trim().Length > 300)
        {
            errors["address"] = ["Address must be at most 300 characters."];
        }

        if (membershipExpiry < today)
        {
            errors["membershipExpiry"] = ["Membership expiry date cannot be in the past."];
        }
    }
}
