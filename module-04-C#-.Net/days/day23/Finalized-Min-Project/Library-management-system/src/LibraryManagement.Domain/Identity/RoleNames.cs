namespace LibraryManagement.Domain.Identity;

/// <summary>
/// Canonical staff roles for the Library Management System.
/// </summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Librarian = "Librarian";
    public const string Assistant = "Assistant";

    public static readonly IReadOnlyList<string> All =
    [
        Admin,
        Librarian,
        Assistant
    ];

    public static bool IsValid(string? role) =>
        !string.IsNullOrWhiteSpace(role) &&
        All.Any(r => string.Equals(r, role.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string? Normalize(string? role) =>
        string.IsNullOrWhiteSpace(role)
            ? null
            : All.FirstOrDefault(r => string.Equals(r, role.Trim(), StringComparison.OrdinalIgnoreCase));
}
