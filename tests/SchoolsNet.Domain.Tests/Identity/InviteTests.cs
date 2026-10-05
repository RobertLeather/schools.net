using SchoolsNet.Domain.Identity;

namespace SchoolsNet.Domain.Tests.Identity;

public sealed class InviteTests
{
    private static Guid RoleId => Guid.CreateVersion7();
    private static Guid CreatorId => Guid.CreateVersion7();

    [Fact]
    public void Create_normalises_email_and_sets_expiry()
    {
        var roleId = RoleId;
        var createdBy = CreatorId;
        var expiresAt = DateTimeOffset.UtcNow.AddHours(24);

        var invite = Invite.Create("  User@School.Test  ", "token-hash", roleId, expiresAt, createdBy);

        Assert.Equal("user@school.test", invite.Email);
        Assert.Equal("token-hash", invite.TokenHash);
        Assert.Equal(roleId, invite.RoleId);
        Assert.Equal(createdBy, invite.CreatedByUserId);
        Assert.Equal(expiresAt, invite.ExpiresAt);
        Assert.Null(invite.AcceptedAt);
        Assert.True(invite.IsPending);
        Assert.False(invite.IsExpired);
    }

    [Fact]
    public void Accept_marks_accepted_raises_event_and_clears_pending()
    {
        var invite = Invite.Create(
            "a@b.co",
            "hash",
            RoleId,
            DateTimeOffset.UtcNow.AddMinutes(10),
            CreatorId);

        invite.Accept();

        Assert.NotNull(invite.AcceptedAt);
        Assert.False(invite.IsPending);
        var accepted = Assert.Single(invite.DomainEvents.OfType<InviteAccepted>());
        Assert.Equal(invite.Id, accepted.InviteId);
        Assert.Equal(invite.Email, accepted.Email);
        Assert.Equal(invite.RoleId, accepted.RoleId);
    }

    [Fact]
    public void Accept_rejects_already_accepted_invite()
    {
        var invite = Invite.Create(
            "a@b.co",
            "hash",
            RoleId,
            DateTimeOffset.UtcNow.AddMinutes(10),
            CreatorId);
        invite.Accept();

        var ex = Assert.Throws<InvalidOperationException>(() => invite.Accept());
        Assert.Contains("already been accepted", ex.Message);
    }

    [Fact]
    public void Accept_rejects_expired_invite()
    {
        var invite = Invite.Create(
            "a@b.co",
            "hash",
            RoleId,
            DateTimeOffset.UtcNow.AddMilliseconds(40),
            CreatorId);

        SpinWait.SpinUntil(() => invite.IsExpired, TimeSpan.FromSeconds(2));

        Assert.True(invite.IsExpired);
        Assert.False(invite.IsPending);

        var ex = Assert.Throws<InvalidOperationException>(() => invite.Accept());
        Assert.Contains("expired", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_blank_email(string? email)
    {
        Assert.Throws<ArgumentException>(() =>
            Invite.Create(email!, "hash", RoleId, DateTimeOffset.UtcNow.AddHours(1), CreatorId));
    }

    [Fact]
    public void Create_rejects_expiry_not_in_future()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            Invite.Create(
                "a@b.co",
                "hash",
                RoleId,
                DateTimeOffset.UtcNow.AddSeconds(-1),
                CreatorId));

        Assert.Equal("expiresAt", ex.ParamName);
    }

    [Fact]
    public void Create_rejects_blank_token_hash()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            Invite.Create(
                "a@b.co",
                "  ",
                RoleId,
                DateTimeOffset.UtcNow.AddHours(1),
                CreatorId));

        Assert.Equal("tokenHash", ex.ParamName);
    }

    [Fact]
    public void Create_rejects_empty_role_or_creator()
    {
        Assert.Throws<ArgumentException>(() =>
            Invite.Create(
                "a@b.co",
                "hash",
                Guid.Empty,
                DateTimeOffset.UtcNow.AddHours(1),
                CreatorId));

        Assert.Throws<ArgumentException>(() =>
            Invite.Create(
                "a@b.co",
                "hash",
                RoleId,
                DateTimeOffset.UtcNow.AddHours(1),
                Guid.Empty));
    }
}
