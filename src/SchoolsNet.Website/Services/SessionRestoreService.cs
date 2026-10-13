using SchoolsNet.Application.Auth;

namespace SchoolsNet.Website.Services;

/// <summary>
/// Copies website session cookies into circuit-scoped <see cref="SessionState"/>
/// and hydrates the signed-in user from <c>GET /api/v1/auth/me</c>.
/// </summary>
public sealed class SessionRestoreService
{
    private readonly SessionState _session;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ApiClient _api;
    private readonly ThemeService _theme;
    private bool _hydrated;

    public SessionRestoreService(
        SessionState session,
        IHttpContextAccessor httpContextAccessor,
        ApiClient api,
        ThemeService theme)
    {
        _session = session;
        _httpContextAccessor = httpContextAccessor;
        _api = api;
        _theme = theme;
    }

    public void RestoreFromCookies()
    {
        if (_session.IsAuthenticated)
        {
            return;
        }

        var snapshot = WebsiteSessionCookies.Read(_httpContextAccessor.HttpContext?.Request);
        if (snapshot is null)
        {
            return;
        }

        Apply(snapshot.SessionId, snapshot.TenantSlug, email: null, displayName: null, roles: null);
    }

    public void RestoreFrom(PersistedWebsiteSession snapshot)
    {
        if (_session.IsAuthenticated || string.IsNullOrWhiteSpace(snapshot.SessionId))
        {
            return;
        }

        Apply(snapshot.SessionId, snapshot.TenantSlug, snapshot.Email, snapshot.DisplayName, snapshot.Roles);
    }

    public PersistedWebsiteSession? Capture()
    {
        if (!_session.IsAuthenticated || string.IsNullOrEmpty(_session.SessionId))
        {
            return null;
        }

        return new PersistedWebsiteSession(
            _session.SessionId,
            _session.TenantSlug,
            _session.Email,
            _session.DisplayName,
            _session.Roles.ToArray());
    }

    public async Task HydrateAsync(CancellationToken cancellationToken = default)
    {
        if (_hydrated || !_session.IsAuthenticated)
        {
            return;
        }

        _hydrated = true;
        var me = await _api.GetAsync<MeDto>("/api/v1/auth/me", cancellationToken);
        if (!me.Succeeded || me.Value is null)
        {
            _session.Clear();
            _session.NotifyChanged();
            return;
        }

        _session.Email = me.Value.Email;
        _session.DisplayName = me.Value.DisplayName;
        _session.Roles = me.Value.Roles;
        if (!string.IsNullOrWhiteSpace(me.Value.PreferredTheme))
        {
            _theme.SetTheme(me.Value.PreferredTheme);
        }

        _session.NotifyChanged();
    }

    private void Apply(
        string sessionId,
        string? tenantSlug,
        string? email,
        string? displayName,
        IReadOnlyList<string>? roles)
    {
        _session.SessionId = sessionId;
        if (!string.IsNullOrWhiteSpace(tenantSlug))
        {
            _session.TenantSlug = tenantSlug;
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            _session.Email = email;
        }

        if (!string.IsNullOrWhiteSpace(displayName))
        {
            _session.DisplayName = displayName;
        }

        if (roles is { Count: > 0 })
        {
            _session.Roles = roles;
        }

        _session.NotifyChanged();
    }
}

public sealed record PersistedWebsiteSession(
    string SessionId,
    string? TenantSlug,
    string? Email,
    string? DisplayName,
    string[] Roles);
