using SchoolsNet.Application.Records;

namespace SchoolsNet.Website.Services;

public sealed class SessionState
{
    public string? SessionId { get; set; }
    public string? TenantSlug { get; set; }
    public string Language { get; set; } = "en";
    public string Theme { get; set; } = "light";
    public string? Email { get; set; }
    public string? DisplayName { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = [];
    public bool IsAuthenticated => !string.IsNullOrEmpty(SessionId);
    public bool IsSchoolAdmin => RoleFieldFilter.IsSchoolAdmin(Roles);
    public bool CanSeeProtectedFields => RoleFieldFilter.CanSeeProtectedFields(Roles);

    public void Clear()
    {
        SessionId = null;
        Email = null;
        DisplayName = null;
        Roles = [];
        Theme = "light";
    }

    public void ApplyLogin(
        string sessionId,
        string tenantSlug,
        string email,
        string displayName,
        IReadOnlyList<string> roles,
        string? theme = null)
    {
        SessionId = sessionId;
        TenantSlug = tenantSlug;
        Email = email;
        DisplayName = displayName;
        Roles = roles;
        if (!string.IsNullOrWhiteSpace(theme))
        {
            Theme = theme.Trim().ToLowerInvariant();
        }
    }

    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();
}
