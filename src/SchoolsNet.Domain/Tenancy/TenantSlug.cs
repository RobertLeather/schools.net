using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Tenancy;

public sealed class TenantSlug : ValueObject
{
    public string Value { get; }

    private TenantSlug(string value) => Value = value;

    public static TenantSlug Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Tenant slug is required.", nameof(value));
        }

        var normalised = value.Trim().ToLowerInvariant();
        if (normalised.Length is < 2 or > 63)
        {
            throw new ArgumentException("Tenant slug must be between 2 and 63 characters.", nameof(value));
        }

        if (!normalised.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
        {
            throw new ArgumentException("Tenant slug may only contain letters, digits, hyphens, and underscores.", nameof(value));
        }

        if (normalised.StartsWith('-') || normalised.EndsWith('-'))
        {
            throw new ArgumentException("Tenant slug cannot start or end with a hyphen.", nameof(value));
        }

        return new TenantSlug(normalised);
    }

    public string ToDatabaseName() => $"school_{Value.Replace('-', '_')}";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
