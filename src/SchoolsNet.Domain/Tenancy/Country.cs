using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Tenancy;

/// <summary>
/// Platform-catalog aggregate: a named country used as a lookup value.
/// </summary>
public sealed class Country : AggregateRoot, ISoftDeletable
{
    public const int NameMaxLength = 200;

    public string Name { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    private Country()
    {
    }

    private Country(Guid id, string name) : base(id)
    {
        Name = name;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static Country Create(string name)
    {
        return new Country(Guid.CreateVersion7(), NormaliseName(name));
    }

    public void Rename(string name)
    {
        EnsureNotDeleted();
        Name = NormaliseName(name);
    }

    public void SoftDelete()
    {
        if (IsDeleted)
        {
            return;
        }

        DeletedAt = DateTimeOffset.UtcNow;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException("A deleted country cannot be modified.");
        }
    }

    private static string NormaliseName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Country name is required.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new ArgumentException(
                $"Country name must be {NameMaxLength} characters or fewer.",
                nameof(name));
        }

        return trimmed;
    }
}
