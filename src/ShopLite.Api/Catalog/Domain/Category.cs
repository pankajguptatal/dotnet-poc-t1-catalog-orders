namespace ShopLite.Api.Catalog.Domain;

/// <summary>A product category, e.g. "Electronics". Entity: identity by <see cref="Id"/>, so a class, not a record.</summary>
public sealed class Category
{
    public const int NameMinLength = 2;
    public const int NameMaxLength = 80;

    public Category(string name, DateTimeOffset createdAt)
    {
        Id = Guid.NewGuid();
        Name = ValidateName(name);
        CreatedAt = createdAt;
    }

    /// <summary>For EF Core materialisation only.</summary>
    private Category()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public void Rename(string name) => Name = ValidateName(name);

    private static string ValidateName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmed = name.Trim();
        if (trimmed.Length is < NameMinLength or > NameMaxLength)
        {
            throw new ArgumentException($"Category name must be {NameMinLength}-{NameMaxLength} characters.", nameof(name));
        }

        return trimmed;
    }
}
