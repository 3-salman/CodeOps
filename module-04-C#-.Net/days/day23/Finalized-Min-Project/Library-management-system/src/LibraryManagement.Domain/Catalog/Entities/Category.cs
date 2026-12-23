namespace LibraryManagement.Domain.Catalog.Entities;

public sealed class Category
{
    private Category()
    {
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Category Create(string name, string? description, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Category name is required.", nameof(name));
        }

        return new Category
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Description = NormalizeOptional(description),
            IsActive = true,
            CreatedAt = createdAt.ToUniversalTime()
        };
    }

    public void Update(string name, string? description, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Category name is required.", nameof(name));
        }

        Name = name.Trim();
        Description = NormalizeOptional(description);
        IsActive = isActive;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
