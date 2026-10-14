using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Tenancy;

/// <summary>
/// Platform-catalog aggregate: a country used as a location lookup value.
/// </summary>
public sealed class Country : AggregateRoot, ISoftDeletable
{
    public const int NameMaxLength = 200;

    public string Name { get; private set; } = null!;
    public string CountryCode { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    private Country()
    {
    }

    private Country(Guid id, string name, string countryCode) : base(id)
    {
        Name = name;
        CountryCode = countryCode;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static Country Create(string name, string countryCode)
    {
        return new Country(
            Guid.CreateVersion7(),
            NormaliseName(name),
            NormaliseCountryCode(countryCode));
    }

    public void Rename(string name)
    {
        EnsureNotDeleted();
        Name = NormaliseName(name);
    }

    public void Update(string name, string countryCode)
    {
        EnsureNotDeleted();
        var normalisedName = NormaliseName(name);
        var normalisedCountryCode = NormaliseCountryCode(countryCode);

        Name = normalisedName;
        CountryCode = normalisedCountryCode;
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

    private static string NormaliseCountryCode(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            throw new ArgumentException("Country code is required.", nameof(countryCode));
        }

        return countryCode.Trim();
    }
}
