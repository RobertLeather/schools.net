using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.People;

public sealed class Contact : AggregateRoot, ISoftDeletable
{
    public PersonName Name { get; private set; } = null!;
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    private Contact()
    {
    }

    private Contact(Guid id, PersonName name, string? email, string? phone) : base(id)
    {
        Name = name;
        Email = email;
        Phone = phone;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static Contact Create(PersonName name, string? email = null, string? phone = null)
    {
        ArgumentNullException.ThrowIfNull(name);

        return new Contact(
            Guid.CreateVersion7(),
            name,
            NormaliseEmail(email),
            NormaliseOptional(phone));
    }

    public void Update(PersonName name, string? email, string? phone)
    {
        EnsureNotDeleted();
        ArgumentNullException.ThrowIfNull(name);

        Name = name;
        Email = NormaliseEmail(email);
        Phone = NormaliseOptional(phone);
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
            throw new InvalidOperationException("A deleted contact cannot be modified.");
        }
    }

    private static string? NormaliseEmail(string? email) =>
        string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();

    private static string? NormaliseOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
