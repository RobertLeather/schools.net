using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Tenancy;

/// <summary>
/// A country-specific school-year lookup in the platform catalog.
/// </summary>
public sealed class SchoolYear : AggregateRoot, ISoftDeletable
{
    public const int NameMaxLength = 30;

    public Guid CountryId { get; private set; }
    public string Name { get; private set; } = null!;
    public int Sequence { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    private SchoolYear()
    {
    }

    private SchoolYear(Guid countryId, string name, int sequence) : base(Guid.CreateVersion7())
    {
        CountryId = countryId;
        Name = name;
        Sequence = sequence;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static SchoolYear Create(Guid countryId, string name, int sequence)
    {
        if (countryId == Guid.Empty)
        {
            throw new ArgumentException("Country ID is required.", nameof(countryId));
        }

        return new SchoolYear(countryId, NormaliseName(name), ValidateSequence(sequence));
    }

    public void Update(Guid countryId, string name, int sequence)
    {
        EnsureNotDeleted();
        if (countryId == Guid.Empty)
        {
            throw new ArgumentException("Country ID is required.", nameof(countryId));
        }

        var normalisedName = NormaliseName(name);
        var validSequence = ValidateSequence(sequence);
        CountryId = countryId;
        Name = normalisedName;
        Sequence = validSequence;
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
            throw new InvalidOperationException("A deleted school year cannot be modified.");
        }
    }

    private static string NormaliseName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("School-year name is required.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new ArgumentException(
                $"School-year name must be {NameMaxLength} characters or fewer.",
                nameof(name));
        }

        return trimmed;
    }

    private static int ValidateSequence(int sequence)
    {
        if (sequence < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sequence),
                "School-year sequence must be greater than zero.");
        }

        return sequence;
    }
}
