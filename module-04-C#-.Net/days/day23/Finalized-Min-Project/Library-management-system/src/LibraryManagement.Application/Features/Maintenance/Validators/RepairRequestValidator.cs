using LibraryManagement.Application.Features.Maintenance.DTOs;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Maintenance.Validators;

public static class RepairRequestValidator
{
    public static Error? ValidateCreate(CreateCopyRepairRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length > 300)
        {
            errors["description"] = ["Description is required and must be at most 300 characters."];
        }

        if (request.EndAt <= request.StartAt)
        {
            errors["endAt"] = ["End date must be after start date."];
        }

        if (request.Cost < 0)
        {
            errors["cost"] = ["Repair cost cannot be negative."];
        }

        if (request.Notes is not null && request.Notes.Trim().Length > 500)
        {
            errors["notes"] = ["Notes must be at most 500 characters."];
        }

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more repair fields are invalid.", errors)
            : null;
    }
}
