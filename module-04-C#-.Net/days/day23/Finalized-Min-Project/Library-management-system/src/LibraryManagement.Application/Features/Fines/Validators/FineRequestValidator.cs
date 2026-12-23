using LibraryManagement.Application.Features.Fines.DTOs;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Fines.Validators;

public static class FineRequestValidator
{
    public static Error? ValidatePayment(RecordPaymentRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.Amount <= 0)
        {
            errors["amount"] = ["Payment amount must be greater than zero."];
        }

        if (request.Reference is not null && request.Reference.Trim().Length > 100)
        {
            errors["reference"] = ["Reference must be at most 100 characters."];
        }

        if (request.Notes is not null && request.Notes.Trim().Length > 300)
        {
            errors["notes"] = ["Notes must be at most 300 characters."];
        }

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more payment fields are invalid.", errors)
            : null;
    }

    public static Error? ValidateRefund(RecordRefundRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.Amount <= 0)
        {
            errors["amount"] = ["Refund amount must be greater than zero."];
        }

        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 300)
        {
            errors["reason"] = ["Refund reason is required and must be at most 300 characters."];
        }

        if (request.Reference is not null && request.Reference.Trim().Length > 100)
        {
            errors["reference"] = ["Reference must be at most 100 characters."];
        }

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more refund fields are invalid.", errors)
            : null;
    }
}
