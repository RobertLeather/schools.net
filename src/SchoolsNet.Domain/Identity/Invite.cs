using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Identity;

public sealed class Invite : AggregateRoot
{
    public string Email { get; private set; } = null!;
    public string TokenHash { get; private set; } = null!;
    public Guid RoleId { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? AcceptedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Invite()
    {
    }

    private Invite(
        Guid id,
        string email,
        string tokenHash,
        Guid roleId,
        DateTimeOffset expiresAt,
        Guid createdByUserId) : base(id)
    {
        Email = email;
        TokenHash = tokenHash;
        RoleId = roleId;
        ExpiresAt = expiresAt;
        CreatedByUserId = createdByUserId;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;
    public bool IsPending => AcceptedAt is null && !IsExpired;

    public static Invite Create(
        string email,
        string tokenHash,
        Guid roleId,
        DateTimeOffset expiresAt,
        Guid createdByUserId)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new ArgumentException("Token hash is required.", nameof(tokenHash));
        }

        if (roleId == Guid.Empty)
        {
            throw new ArgumentException("Role id is required.", nameof(roleId));
        }

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Created-by user id is required.", nameof(createdByUserId));
        }

        if (expiresAt <= DateTimeOffset.UtcNow)
        {
            throw new ArgumentException("Expiry must be in the future.", nameof(expiresAt));
        }

        return new Invite(
            Guid.CreateVersion7(),
            email.Trim().ToLowerInvariant(),
            tokenHash,
            roleId,
            expiresAt,
            createdByUserId);
    }

    public void Accept()
    {
        if (AcceptedAt is not null)
        {
            throw new InvalidOperationException("Invite has already been accepted.");
        }

        if (IsExpired)
        {
            throw new InvalidOperationException("Invite has expired.");
        }

        AcceptedAt = DateTimeOffset.UtcNow;
        Raise(new InviteAccepted(Id, Email, RoleId));
    }
}
