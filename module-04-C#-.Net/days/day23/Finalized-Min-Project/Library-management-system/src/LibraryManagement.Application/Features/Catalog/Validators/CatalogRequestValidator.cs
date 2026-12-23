using LibraryManagement.Application.Features.Catalog.DTOs;
using LibraryManagement.BuildingBlocks.Results;

namespace LibraryManagement.Application.Features.Catalog.Validators;

public static class CatalogRequestValidator
{
    public static Error? ValidateCategory(string name, string? description)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            errors["name"] = ["Category name is required and must be at most 100 characters."];
        }

        if (description is not null && description.Trim().Length > 500)
        {
            errors["description"] = ["Description must be at most 500 characters."];
        }

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more category fields are invalid.", errors)
            : null;
    }

    public static Error? ValidateBook(
        Guid categoryId,
        string isbn,
        string title,
        string author,
        string? publisher,
        int publishedYear,
        string language,
        decimal replacementCost,
        string? shelfLocation,
        string? summary,
        int currentYear)
    {
        var errors = new Dictionary<string, string[]>();

        if (categoryId == Guid.Empty)
        {
            errors["categoryId"] = ["Category ID is required."];
        }

        var normalizedIsbn = (isbn ?? string.Empty).Replace("-", string.Empty).Replace(" ", string.Empty).Trim();
        if (normalizedIsbn.Length < 10 || normalizedIsbn.Length > 20)
        {
            errors["isbn"] = ["ISBN must be between 10 and 20 characters (excluding hyphens/spaces)."];
        }

        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 250)
        {
            errors["title"] = ["Title is required and must be at most 250 characters."];
        }

        if (string.IsNullOrWhiteSpace(author) || author.Trim().Length > 200)
        {
            errors["author"] = ["Author is required and must be at most 200 characters."];
        }

        if (publisher is not null && publisher.Trim().Length > 150)
        {
            errors["publisher"] = ["Publisher must be at most 150 characters."];
        }

        if (publishedYear < 1400 || publishedYear > currentYear + 1)
        {
            errors["publishedYear"] = [$"Published year must be between 1400 and {currentYear + 1}."];
        }

        if (string.IsNullOrWhiteSpace(language) || language.Trim().Length > 50)
        {
            errors["language"] = ["Language is required and must be at most 50 characters."];
        }

        if (replacementCost <= 0)
        {
            errors["replacementCost"] = ["Replacement cost must be greater than zero."];
        }

        if (shelfLocation is not null && shelfLocation.Trim().Length > 60)
        {
            errors["shelfLocation"] = ["Shelf location must be at most 60 characters."];
        }

        if (summary is not null && summary.Trim().Length > 1000)
        {
            errors["summary"] = ["Summary must be at most 1000 characters."];
        }

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more book fields are invalid.", errors)
            : null;
    }

    public static Error? ValidateCreateCopy(CreateBookCopyRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.BookId == Guid.Empty)
        {
            errors["bookId"] = ["Book ID is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Barcode) || request.Barcode.Trim().Length > 50)
        {
            errors["barcode"] = ["Barcode is required and must be at most 50 characters."];
        }

        if (request.Notes is not null && request.Notes.Trim().Length > 500)
        {
            errors["notes"] = ["Notes must be at most 500 characters."];
        }

        return errors.Count > 0
            ? Error.Validation("validation_failed", "One or more book copy fields are invalid.", errors)
            : null;
    }
}
