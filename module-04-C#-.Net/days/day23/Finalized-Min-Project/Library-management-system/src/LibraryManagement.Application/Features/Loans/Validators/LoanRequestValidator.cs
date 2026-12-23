using LibraryManagement.Application.Features.Loans.DTOs;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Loans.Validators;

public static class LoanRequestValidator
{
    public static Error? ValidateCheckout(CheckoutLoanRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.MemberId == Guid.Empty)
        {
            errors["memberId"] = ["Member ID is required."];
        }

        if (request.BookCopyId == Guid.Empty)
        {
            errors["bookCopyId"] = ["Book copy ID is required."];
        }

        if (request.LoanDays.HasValue && (request.LoanDays.Value < 1 || request.LoanDays.Value > 180))
        {
            errors["loanDays"] = ["Loan days must be between 1 and 180."];
        }

        if (request.Notes is not null && request.Notes.Trim().Length > 500)
        {
            errors["notes"] = ["Notes must be at most 500 characters."];
        }

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more checkout fields are invalid.", errors)
            : null;
    }

    public static Error? ValidateReturn(ReturnLoanRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.DamageFee < 0)
        {
            errors["damageFee"] = ["Damage fee cannot be negative."];
        }

        if (request.Discount < 0)
        {
            errors["discount"] = ["Discount cannot be negative."];
        }

        if (request.Notes is not null && request.Notes.Trim().Length > 500)
        {
            errors["notes"] = ["Notes must be at most 500 characters."];
        }

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more return fields are invalid.", errors)
            : null;
    }
}
