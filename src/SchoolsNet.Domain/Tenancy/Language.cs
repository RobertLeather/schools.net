using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Tenancy;

/// <summary>
/// A platform-catalog language lookup associated with a country.
/// </summary>
public sealed class Language : AggregateRoot, ISoftDeletable
{
    public const int NameMaxLength = 200;

    public Guid CountryId { get; private set; }
    public string Name { get; private set; } = null!;
    public string CultureCode { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    private Language()
    {
    }

    private Language(Guid countryId, string name, string cultureCode) : base(Guid.CreateVersion7())
    {
        CountryId = countryId;
        Name = name;
        CultureCode = cultureCode;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static Language Create(Guid countryId, string name, string cultureCode)
    {
        if (countryId == Guid.Empty)
        {
            throw new ArgumentException("Country ID is required.", nameof(countryId));
        }

        return new Language(countryId, NormaliseName(name), NormaliseCultureCode(cultureCode));
    }

    public void Update(string name, string cultureCode)
    {
        EnsureNotDeleted();
        Name = NormaliseName(name);
        CultureCode = NormaliseCultureCode(cultureCode);
    }

    public void Rename(string name) => Update(name, CultureCode);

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
            throw new InvalidOperationException("A deleted language cannot be modified.");
        }
    }

    private static string NormaliseName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Language name is required.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > NameMaxLength)
        {
            throw new ArgumentException(
                $"Language name must be {NameMaxLength} characters or fewer.",
                nameof(name));
        }

        return trimmed;
    }

    private static string NormaliseCultureCode(string cultureCode)
    {
        if (string.IsNullOrWhiteSpace(cultureCode))
        {
            throw new ArgumentException("Language culture code is required.", nameof(cultureCode));
        }

        var normalised = cultureCode.Trim().ToLowerInvariant();
        if (!SupportedLanguages.IsSupported(normalised))
        {
            throw new ArgumentException("Language culture code is not supported.", nameof(cultureCode));
        }

        return normalised;
    }
}
