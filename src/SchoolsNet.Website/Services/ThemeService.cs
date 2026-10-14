using SchoolsNet.Domain.Identity;

namespace SchoolsNet.Website.Services;

/// <summary>
/// MIS appearance (light/dark). Cookie is for first paint after login or Settings save;
/// the source of truth is the user record returned from login and GET /auth/me.
/// </summary>
public sealed class ThemeService
{
    public const string CookieName = "schoolsnet.theme";

    private readonly SessionState _session;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ThemeService(SessionState session, IHttpContextAccessor httpContextAccessor)
    {
        _session = session;
        _httpContextAccessor = httpContextAccessor;
        var fromCookie = ReadCookie();
        if (!string.IsNullOrEmpty(fromCookie))
        {
            _session.Theme = fromCookie;
        }
    }

    public IReadOnlyList<string> Supported => UiThemes.All;

    public string Current => UiThemes.Normalise(_session.Theme);

    public bool CookieMatches(string theme)
    {
        var cookie = ReadCookie();
        return string.Equals(cookie, UiThemes.Normalise(theme), StringComparison.OrdinalIgnoreCase);
    }

    public void SetTheme(string theme)
    {
        var normalised = UiThemes.Normalise(theme);
        _session.Theme = normalised;
        TryPersistCookie(normalised);
        _session.NotifyChanged();
    }

    public static string SwitchPath(string theme, string redirectUri)
    {
        var normalised = UiThemes.Normalise(theme);
        var target = string.IsNullOrWhiteSpace(redirectUri) ? "/mis" : redirectUri;
        return $"/theme?theme={Uri.EscapeDataString(normalised)}&redirectUri={Uri.EscapeDataString(target)}";
    }

    public static void WriteThemeCookie(HttpResponse response, string theme, bool secure)
    {
        var normalised = UiThemes.Normalise(theme);
        response.Cookies.Append(CookieName, normalised, CreateCookieOptions(secure, DateTimeOffset.UtcNow.AddYears(1)));
    }

    public static void ClearThemeCookie(HttpResponse response, bool secure)
    {
        response.Cookies.Delete(CookieName, CreateCookieOptions(secure, DateTimeOffset.UnixEpoch));
    }

    private string? ReadCookie()
    {
        var request = _httpContextAccessor.HttpContext?.Request;
        if (request is null || !request.Cookies.TryGetValue(CookieName, out var raw))
        {
            return null;
        }

        return UiThemes.IsSupported(raw) ? UiThemes.Normalise(raw) : null;
    }

    private void TryPersistCookie(string theme)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null || httpContext.Response.HasStarted)
        {
            return;
        }

        WriteThemeCookie(httpContext.Response, theme, httpContext.Request.IsHttps);
    }

    private static CookieOptions CreateCookieOptions(bool secure, DateTimeOffset expiresAt) => new()
    {
        Expires = expiresAt.UtcDateTime,
        IsEssential = true,
        SameSite = SameSiteMode.Lax,
        Secure = secure,
        HttpOnly = false,
        Path = "/"
    };
}
