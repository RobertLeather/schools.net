using SchoolsNet.Domain.Common;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Identity;

/// <summary>
/// School-scoped login principal. Email uniqueness is enforced per school database
/// (not globally across tenants).
/// </summary>
public sealed class UserAccount : AggregateRoot, ISoftDeletable
{
    private readonly List<string> _roles = [];

    public string Email { get; private set; } = null!;
    public string? PasswordHash { get; private set; }
    public string DisplayName { get; private set; } = null!;
    public string PreferredLanguage { get; private set; } = "en";
    public string PreferredTheme { get; private set; } = UiThemes.Light;
    public bool IsLockedOut { get; private set; }
    public int FailedLoginCount { get; private set; }
    public DateTimeOffset? LockoutEnd { get; private set; }
    public DateTimeOffset? LastLoginAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;
    public IReadOnlyCollection<string> Roles => _roles.AsReadOnly();

    private UserAccount()
    {
    }

    private UserAccount(
        Guid id,
        string email,
        string displayName,
        string? passwordHash,
        string preferredLanguage) : base(id)
    {
        Email = email;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        PreferredLanguage = preferredLanguage;
        PreferredTheme = UiThemes.Light;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static UserAccount CreateLocal(
        string email,
        string displayName,
        string passwordHash,
        string preferredLanguage = "en")
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Password hash is required for local accounts.", nameof(passwordHash));
        }

        var account = CreateCore(email, displayName, passwordHash, preferredLanguage);
        account.Raise(new UserAccountCreated(account.Id, account.Email));
        return account;
    }

    public static UserAccount CreateFromInvite(
        string email,
        string displayName,
        string? passwordHash,
        string preferredLanguage = "en")
    {
        var account = CreateCore(email, displayName, passwordHash, preferredLanguage);
        account.Raise(new UserAccountCreated(account.Id, account.Email));
        return account;
    }

    /// <summary>SSO / OIDC account with no local password (SEC-03 live path).</summary>
    public static UserAccount CreateFromExternalIdp(
        string email,
        string displayName,
        string preferredLanguage = "en")
    {
        var account = CreateCore(email, displayName, passwordHash: null, preferredLanguage);
        account.Raise(new UserAccountCreated(account.Id, account.Email));
        return account;
    }

    public void RecordFailedLogin(int maxAttempts, int lockoutMinutes)
    {
        EnsureNotDeleted();

        if (maxAttempts < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxAttempts), "Max attempts must be at least 1.");
        }

        if (lockoutMinutes < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(lockoutMinutes), "Lockout minutes must be at least 1.");
        }

        if (IsCurrentlyLockedOut())
        {
            return;
        }

        FailedLoginCount++;
        if (FailedLoginCount < maxAttempts)
        {
            return;
        }

        IsLockedOut = true;
        LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(lockoutMinutes);
        Raise(new UserLockedOut(Id, LockoutEnd.Value));
    }

    public void RecordSuccessfulLogin()
    {
        EnsureNotDeleted();

        if (IsCurrentlyLockedOut())
        {
            throw new InvalidOperationException("Cannot record a successful login while the account is locked out.");
        }

        FailedLoginCount = 0;
        IsLockedOut = false;
        LockoutEnd = null;
        LastLoginAt = DateTimeOffset.UtcNow;
    }

    public void SetPasswordHash(string passwordHash)
    {
        EnsureNotDeleted();

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        }

        PasswordHash = passwordHash;
    }

    public void SetPreferredLanguage(string language)
    {
        EnsureNotDeleted();
        PreferredLanguage = SupportedLanguages.Normalise(language);
    }

    public void SetPreferredTheme(string theme)
    {
        EnsureNotDeleted();
        PreferredTheme = UiThemes.Normalise(theme);
    }

    public void SoftDelete()
    {
        if (IsDeleted)
        {
            return;
        }

        DeletedAt = DateTimeOffset.UtcNow;
    }

    public void Unlock()
    {
        EnsureNotDeleted();
        IsLockedOut = false;
        LockoutEnd = null;
        FailedLoginCount = 0;
    }

    public void AssignRole(string roleName)
    {
        EnsureNotDeleted();

        if (string.IsNullOrWhiteSpace(roleName))
        {
            throw new ArgumentException("Role name is required.", nameof(roleName));
        }

        var normalised = roleName.Trim().ToLowerInvariant();
        if (_roles.Contains(normalised, StringComparer.Ordinal))
        {
            return;
        }

        _roles.Add(normalised);
    }

    public bool IsCurrentlyLockedOut()
    {
        if (!IsLockedOut)
        {
            return false;
        }

        if (LockoutEnd is null || LockoutEnd > DateTimeOffset.UtcNow)
        {
            return true;
        }

        IsLockedOut = false;
        LockoutEnd = null;
        return false;
    }

    private static UserAccount CreateCore(
        string email,
        string displayName,
        string? passwordHash,
        string preferredLanguage)
    {
        var normalisedEmail = NormaliseEmail(email);
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("Display name is required.", nameof(displayName));
        }

        return new UserAccount(
            Guid.CreateVersion7(),
            normalisedEmail,
            displayName.Trim(),
            string.IsNullOrWhiteSpace(passwordHash) ? null : passwordHash,
            SupportedLanguages.Normalise(preferredLanguage));
    }

    private static string NormaliseEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        return email.Trim().ToLowerInvariant();
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException("A deleted user account cannot be modified.");
        }
    }
}
