using SchoolsNet.Domain.Identity;

namespace SchoolsNet.Domain.Tests.Identity;

public sealed class UserAccountTests
{
    [Fact]
    public void CreateLocal_normalises_email_and_language()
    {
        var user = UserAccount.CreateLocal(
            "  Teacher@School.Example  ",
            "  Pat Teacher  ",
            "hash",
            "ES");

        Assert.Equal("teacher@school.example", user.Email);
        Assert.Equal("Pat Teacher", user.DisplayName);
        Assert.Equal("hash", user.PasswordHash);
        Assert.Equal("es", user.PreferredLanguage);
        Assert.Equal(UiThemes.Light, user.PreferredTheme);
        Assert.False(user.IsLockedOut);
        Assert.Equal(0, user.FailedLoginCount);
        Assert.Contains(user.DomainEvents, e => e is UserAccountCreated);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateLocal_rejects_blank_email(string? email)
    {
        Assert.Throws<ArgumentException>(() =>
            UserAccount.CreateLocal(email!, "Name", "hash"));
    }

    [Fact]
    public void CreateLocal_rejects_blank_password_hash()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            UserAccount.CreateLocal("a@b.co", "Name", "  "));

        Assert.Equal("passwordHash", ex.ParamName);
    }

    [Fact]
    public void RecordFailedLogin_locks_out_after_max_attempts()
    {
        var user = UserAccount.CreateLocal("a@b.co", "A", "hash");

        for (var i = 0; i < 4; i++)
        {
            user.RecordFailedLogin(maxAttempts: 5, lockoutMinutes: 15);
            Assert.False(user.IsCurrentlyLockedOut());
        }

        user.RecordFailedLogin(maxAttempts: 5, lockoutMinutes: 15);

        Assert.Equal(5, user.FailedLoginCount);
        Assert.True(user.IsLockedOut);
        Assert.True(user.IsCurrentlyLockedOut());
        Assert.NotNull(user.LockoutEnd);
        Assert.True(user.LockoutEnd > DateTimeOffset.UtcNow);
        Assert.Contains(user.DomainEvents, e => e is UserLockedOut);
    }

    [Fact]
    public void RecordSuccessfulLogin_resets_failed_count_and_lockout_flags()
    {
        var user = UserAccount.CreateLocal("a@b.co", "A", "hash");
        user.RecordFailedLogin(maxAttempts: 3, lockoutMinutes: 15);
        user.RecordFailedLogin(maxAttempts: 3, lockoutMinutes: 15);

        Assert.Equal(2, user.FailedLoginCount);

        user.RecordSuccessfulLogin();

        Assert.Equal(0, user.FailedLoginCount);
        Assert.False(user.IsLockedOut);
        Assert.Null(user.LockoutEnd);
        Assert.NotNull(user.LastLoginAt);
        Assert.False(user.IsCurrentlyLockedOut());
    }

    [Fact]
    public void RecordSuccessfulLogin_rejects_while_currently_locked_out()
    {
        var user = UserAccount.CreateLocal("a@b.co", "A", "hash");
        for (var i = 0; i < 5; i++)
        {
            user.RecordFailedLogin(maxAttempts: 5, lockoutMinutes: 30);
        }

        var ex = Assert.Throws<InvalidOperationException>(() => user.RecordSuccessfulLogin());
        Assert.Contains("locked", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Unlock_clears_lockout_state()
    {
        var user = UserAccount.CreateLocal("a@b.co", "A", "hash");
        for (var i = 0; i < 5; i++)
        {
            user.RecordFailedLogin(maxAttempts: 5, lockoutMinutes: 15);
        }

        user.Unlock();

        Assert.False(user.IsLockedOut);
        Assert.Null(user.LockoutEnd);
        Assert.Equal(0, user.FailedLoginCount);
        Assert.False(user.IsCurrentlyLockedOut());
    }

    [Fact]
    public void CreateFromInvite_allows_null_password_hash()
    {
        var user = UserAccount.CreateFromInvite("invitee@school.test", "Invitee", null, "cy");

        Assert.Equal("invitee@school.test", user.Email);
        Assert.Null(user.PasswordHash);
        Assert.Equal("cy", user.PreferredLanguage);
    }

    [Fact]
    public void CreateFromExternalIdp_creates_passwordless_account()
    {
        var user = UserAccount.CreateFromExternalIdp("sso@oak.schools.local", "SSO User", "es");

        Assert.Equal("sso@oak.schools.local", user.Email);
        Assert.Equal("SSO User", user.DisplayName);
        Assert.Null(user.PasswordHash);
        Assert.Equal("es", user.PreferredLanguage);
        Assert.Contains(user.DomainEvents, e => e is UserAccountCreated);
    }

    [Fact]
    public void SetPreferredTheme_normalises_dark()
    {
        var user = UserAccount.CreateLocal("a@b.co", "A", "hash");

        user.SetPreferredTheme("DARK");

        Assert.Equal(UiThemes.Dark, user.PreferredTheme);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("sepia")]
    public void SetPreferredTheme_falls_back_to_light(string? theme)
    {
        var user = UserAccount.CreateLocal("a@b.co", "A", "hash");

        user.SetPreferredTheme(theme!);

        Assert.Equal(UiThemes.Light, user.PreferredTheme);
    }
}
