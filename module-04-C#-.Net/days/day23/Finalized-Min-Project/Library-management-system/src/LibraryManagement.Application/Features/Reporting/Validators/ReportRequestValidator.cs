using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Reporting.Validators;

public static class ReportRequestValidator
{
    public static Error? ValidateRange(DateTimeOffset from, DateTimeOffset to)
    {
        if (to <= from)
        {
            return Error.Validation(
                "invalid_date_range",
                "The 'to' timestamp must be after the 'from' timestamp.",
                new Dictionary<string, string[]>
                {
                    ["to"] = ["'to' must be after 'from'."]
                });
        }

        return null;
    }
}
