using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Tenancy;

/// <summary>
/// Platform-catalog aggregate: one school tenant and its dedicated PostgreSQL database name.
/// </summary>
public sealed class Tenant : AggregateRoot, ISoftDeletable
{
    public TenantSlug Slug { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string DatabaseName { get; private set; } = null!;
    public string? Urn { get; private set; }
    public string? LaEstab { get; private set; }
    public SchoolPhase Phase { get; private set; }
    public TenantStatus Status { get; private set; }
    public string DefaultLanguage { get; private set; } = "en";
    public Guid? CountryId { get; private set; }
    public Guid? MatId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue || Status == TenantStatus.Deleted;

    private Tenant()
    {
    }

    private Tenant(
        Guid id,
        TenantSlug slug,
        string name,
        string databaseName,
        SchoolPhase phase,
        string? urn,
        string? laEstab,
        string defaultLanguage,
        Guid? countryId,
        Guid? matId) : base(id)
    {
        Slug = slug;
        Name = name;
        DatabaseName = databaseName;
        Phase = phase;
        Urn = urn;
        LaEstab = laEstab;
        DefaultLanguage = defaultLanguage;
        CountryId = countryId;
        MatId = matId;
        Status = TenantStatus.Provisional;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static Tenant Provision(
        TenantSlug slug,
        string name,
        SchoolPhase phase,
        string? urn = null,
        string? laEstab = null,
        string defaultLanguage = "en",
        Guid? matId = null,
        string? databaseName = null,
        Guid? countryId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Tenant name is required.", nameof(name));
        }

        var dbName = string.IsNullOrWhiteSpace(databaseName)
            ? slug.ToDatabaseName()
            : databaseName.Trim().ToLowerInvariant();

        ValidateDatabaseName(dbName);

        var culture = SupportedLanguages.Normalise(defaultLanguage);

        var tenant = new Tenant(
            Guid.CreateVersion7(),
            slug,
            name.Trim(),
            dbName,
            phase,
            string.IsNullOrWhiteSpace(urn) ? null : urn.Trim(),
            string.IsNullOrWhiteSpace(laEstab) ? null : laEstab.Trim(),
            culture,
            countryId,
            matId);

        tenant.Raise(new TenantProvisioned(tenant.Id, tenant.Slug.Value, tenant.DatabaseName));
        return tenant;
    }

    public void Activate()
    {
        if (Status == TenantStatus.Deleted)
        {
            throw new InvalidOperationException("A deleted tenant cannot be activated.");
        }

        Status = TenantStatus.Active;
    }

    public void Suspend()
    {
        if (Status == TenantStatus.Deleted)
        {
            throw new InvalidOperationException("A deleted tenant cannot be suspended.");
        }

        Status = TenantStatus.Suspended;
    }

    public void SoftDelete()
    {
        Status = TenantStatus.Deleted;
        DeletedAt = DateTimeOffset.UtcNow;
    }

    public void SetDefaultLanguage(string language)
    {
        DefaultLanguage = SupportedLanguages.Normalise(language);
    }

    public void SetCountry(Guid countryId)
    {
        if (countryId == Guid.Empty)
        {
            throw new ArgumentException("Country ID is required.", nameof(countryId));
        }

        CountryId = countryId;
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Tenant name is required.", nameof(name));
        }

        Name = name.Trim();
    }

    public void SetStatutoryIdentifiers(string? urn, string? laEstab)
    {
        Urn = string.IsNullOrWhiteSpace(urn) ? null : urn.Trim();
        LaEstab = string.IsNullOrWhiteSpace(laEstab) ? null : laEstab.Trim();
    }

    public void AssignToMat(Guid matId)
    {
        if (matId == Guid.Empty)
        {
            throw new ArgumentException("MAT id is required.", nameof(matId));
        }

        MatId = matId;
    }

    private static void ValidateDatabaseName(string databaseName)
    {
        if (databaseName.Length is < 3 or > 63)
        {
            throw new ArgumentException("Database name must be between 3 and 63 characters.", nameof(databaseName));
        }

        if (!databaseName.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
        {
            throw new ArgumentException("Database name may only contain letters, digits, and underscores.", nameof(databaseName));
        }
    }
}
