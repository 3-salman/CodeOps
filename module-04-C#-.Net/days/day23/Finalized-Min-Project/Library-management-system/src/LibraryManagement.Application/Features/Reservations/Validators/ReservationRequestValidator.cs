using LibraryManagement.Application.Features.Reservations.DTOs;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Reservations.Validators;

public static class ReservationRequestValidator
{
    public static Error? ValidateCreate(CreateReservationRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.MemberId == Guid.Empty)
        {
            errors["memberId"] = ["Member ID is required."];
        }

        if (request.BookId == Guid.Empty)
        {
            errors["bookId"] = ["Book ID is required."];
        }

        if (request.Notes is not null && request.Notes.Trim().Length > 500)
        {
            errors["notes"] = ["Notes must be at most 500 characters."];
        }

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more reservation fields are invalid.", errors)
            : null;
    }
}
