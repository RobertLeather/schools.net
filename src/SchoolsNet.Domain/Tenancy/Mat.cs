using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Tenancy;

public sealed class Mat : AggregateRoot, ISoftDeletable
{
    public string Name { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    private Mat()
    {
    }

    private Mat(Guid id, string name, string slug) : base(id)
    {
        Name = name;
        Slug = slug;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static Mat Create(string name, string slug)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("MAT name is required.", nameof(name));
        }

        var normalisedSlug = TenantSlug.Create(slug).Value;
        return new Mat(Guid.CreateVersion7(), name.Trim(), normalisedSlug);
    }

    public void SoftDelete() => DeletedAt = DateTimeOffset.UtcNow;
}
